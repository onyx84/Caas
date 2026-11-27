using Caas.Application.Features.Chat;
using Caas.Application.Features.Chat.GetConversations;
using Caas.Domain.Entities;
using Caas.Tests.TestSupport;

namespace Caas.Tests.Chat;

/// <summary>Seed: Acme = alice, anne; Globex = bob; a group room shared by alice and bob.</summary>
public class GetConversationsQueryHandlerTests : IAsyncLifetime
{
    private static readonly DateTime Start = new(2026, 1, 15, 9, 0, 0, DateTimeKind.Utc);
    private TestDatabase _db = null!;
    private ApplicationUser _alice = null!;
    private ApplicationUser _anne = null!;
    private ApplicationUser _bob = null!;

    public async Task InitializeAsync()
    {
        _db = await new TestDatabase().SeedSharedRoomAsync();
        _alice = _db.AcmeUser;
        _bob = _db.GlobexUser;
        _anne = await _db.AddUserAsync("anne", _db.Acme);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Colleague_without_a_conversation_is_listed_with_no_room_yet()
    {
        var anne = Single(await ConversationsOf(_alice), "anne");

        Assert.Null(anne.RoomId);
        Assert.Equal(ChatRoomType.Direct, anne.Type);
        Assert.Equal(0, anne.UnreadMessageCount);
        Assert.False(anne.IsArchived);
    }

    [Fact]
    public async Task User_of_another_organization_is_not_a_contact_without_a_grant()
    {
        var conversations = await ConversationsOf(_alice);

        Assert.DoesNotContain(conversations, c => c.Type == ChatRoomType.Direct && c.Users.Any(u => u.UserId == _bob.Id));
    }

    [Fact]
    public async Task Group_room_lists_its_name_and_the_other_members()
    {
        var group = Assert.Single(await ConversationsOf(_alice), c => c.Type == ChatRoomType.Group);

        Assert.Equal(_db.SharedRoom.Id, group.RoomId);
        Assert.Equal(_db.SharedRoom.Name, group.Name);
        Assert.Equal(["bob"], group.Users.Select(u => u.Name));
    }

    [Fact]
    public async Task Group_room_with_only_the_caller_is_hidden()
    {
        await using (var context = _db.CreateContext())
        {
            context.ChatRooms.Add(new ChatRoom
            {
                Id = Guid.NewGuid(), Name = "Just me", Members = [new ChatRoomMember { UserId = _anne.Id }]
            });
            await context.SaveChangesAsync();
        }

        Assert.DoesNotContain(await ConversationsOf(_anne), c => c.Name == "Just me");
    }

    [Fact]
    public async Task Unread_count_includes_only_others_messages_after_the_read_cursor()
    {
        var room = await _db.AddDirectRoomAsync(_alice, _anne);
        await AddMessagesAsync(room, (_anne, 1), (_alice, 2), (_anne, 3), (_anne, 4));
        await SetLastReadAsync(room, _alice, Start.AddMinutes(1));

        var anne = Single(await ConversationsOf(_alice), "anne");

        Assert.Equal(room.Id, anne.RoomId);
        Assert.Equal(2, anne.UnreadMessageCount);
        Assert.Equal(Start.AddMinutes(4), anne.LastMessageAt);
    }

    [Fact]
    public async Task Externally_granted_user_is_a_contact_on_both_sides()
    {
        await _db.GrantExternalAccessAsync(_db.Acme, _bob);

        Assert.Null(Single(await ConversationsOf(_alice), "bob").RoomId);
        Assert.Contains(await ConversationsOf(_bob), c => c.Type == ChatRoomType.Direct && c.Users.Single().Name == "anne");
    }

    [Fact]
    public async Task Revoked_contact_with_history_stays_listed_as_archived()
    {
        await _db.GrantExternalAccessAsync(_db.Acme, _bob);
        var room = await _db.AddDirectRoomAsync(_alice, _bob);
        await _db.RevokeExternalAccessAsync(_db.Acme, _bob);

        var bob = Single(await ConversationsOf(_alice), "bob");

        Assert.Equal(room.Id, bob.RoomId);
        Assert.True(bob.IsArchived);
    }

    [Fact]
    public async Task Revoked_contact_without_history_disappears()
    {
        await _db.GrantExternalAccessAsync(_db.Acme, _bob);
        await _db.RevokeExternalAccessAsync(_db.Acme, _bob);

        Assert.DoesNotContain(await ConversationsOf(_alice), c => c.Type == ChatRoomType.Direct && c.Users.Any(u => u.UserId == _bob.Id));
    }

    [Fact]
    public async Task Most_recent_activity_comes_first()
    {
        var direct = await _db.AddDirectRoomAsync(_alice, _anne);
        await AddMessagesAsync(direct, (_anne, 1));
        await AddMessagesAsync(_db.SharedRoom, (_bob, 2));

        var conversations = await ConversationsOf(_alice);

        Assert.Equal([_db.SharedRoom.Id, direct.Id], conversations.Take(2).Select(c => c.RoomId!.Value));
    }

    private static ConversationDto Single(IEnumerable<ConversationDto> conversations, string userName) =>
        Assert.Single(conversations, c => c.Type == ChatRoomType.Direct && c.Users.Single().Name == userName);

    private async Task<IReadOnlyList<ConversationDto>> ConversationsOf(ApplicationUser user)
    {
        await using var context = _db.CreateContext();
        return await new GetConversationsQueryHandler(context, new ChatAccessRules(context))
            .Handle(new GetConversationsQuery(user.Id, user.OrganizationId), CancellationToken.None);
    }

    private async Task AddMessagesAsync(ChatRoom room, params (ApplicationUser Sender, int Minute)[] messages)
    {
        await using var context = _db.CreateContext();
        context.ChatMessages.AddRange(messages.Select(m => new ChatMessage
        {
            Id = Guid.CreateVersion7(),
            ChatRoomId = room.Id,
            SenderUserId = m.Sender.Id,
            SenderOrganizationId = m.Sender.OrganizationId,
            Content = $"minute {m.Minute}",
            CreatedAt = Start.AddMinutes(m.Minute)
        }));
        await context.SaveChangesAsync();
    }

    private async Task SetLastReadAsync(ChatRoom room, ApplicationUser user, DateTime readAt)
    {
        await using var context = _db.CreateContext();
        var member = context.ChatRoomMembers.Single(m => m.ChatRoomId == room.Id && m.UserId == user.Id);
        member.MarkReadUpTo(readAt);
        await context.SaveChangesAsync();
    }
}
