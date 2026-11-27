using Caas.Abstractions.Chat;
using Caas.Application.Features.Chat;
using Caas.Application.Features.Chat.PersistMessage;
using Caas.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Caas.Tests.Chat;

public class PersistChatMessageHandlerTests
{
    private static readonly DateTime SentAt = new(2026, 1, 15, 9, 0, 0, DateTimeKind.Utc);
    private readonly IChatBroadcaster _broadcaster = Substitute.For<IChatBroadcaster>();

    [Fact]
    public async Task Stores_message_from_members_of_each_participating_organization()
    {
        var db = await new TestDatabase().SeedSharedRoomAsync();
        var fromAcme = MessageFrom(db.AcmeUser.Id, db.Acme.Id, db.SharedRoom.Id);
        var fromGlobex = MessageFrom(db.GlobexUser.Id, db.Globex.Id, db.SharedRoom.Id);

        await HandleAsync(db, fromAcme);
        await HandleAsync(db, fromGlobex);

        await using var context = db.CreateContext();
        var stored = await context.ChatMessages.OrderBy(x => x.CreatedAt).ToListAsync();
        Assert.Collection(stored,
            message =>
            {
                Assert.Equal(fromAcme.MessageId, message.Id);
                Assert.Equal(db.Acme.Id, message.SenderOrganizationId);
                Assert.Equal(fromAcme.Content, message.Content);
                Assert.Equal(SentAt, message.CreatedAt);
            },
            message => Assert.Equal(db.Globex.Id, message.SenderOrganizationId));
    }

    [Fact]
    public async Task Delivers_the_message_to_the_room_after_storing_it()
    {
        var db = await new TestDatabase().SeedSharedRoomAsync();
        var message = MessageFrom(db.AcmeUser.Id, db.Acme.Id, db.SharedRoom.Id);

        await HandleAsync(db, message);

        await _broadcaster.Received(1).BroadcastAsync(
            message.ToDto(),
            Arg.Is<IReadOnlyCollection<Guid>>(ids => ids.Order().SequenceEqual(new[] { db.AcmeUser.Id, db.GlobexUser.Id }.Order())),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Storing_marks_the_room_read_for_the_sender_only()
    {
        var db = await new TestDatabase().SeedSharedRoomAsync();

        await HandleAsync(db, MessageFrom(db.AcmeUser.Id, db.Acme.Id, db.SharedRoom.Id));

        await using var context = db.CreateContext();
        var members = await context.ChatRoomMembers.ToDictionaryAsync(m => m.UserId, m => m.LastReadAt);
        Assert.Equal(SentAt, members[db.AcmeUser.Id]);
        Assert.Null(members[db.GlobexUser.Id]);
    }

    [Fact]
    public async Task Drops_message_from_user_who_is_not_a_room_member()
    {
        var db = await new TestDatabase().SeedSharedRoomAsync();

        await HandleAsync(db, MessageFrom(Guid.NewGuid(), db.Acme.Id, db.SharedRoom.Id));

        await using var context = db.CreateContext();
        Assert.Empty(context.ChatMessages);
        await AssertNothingDeliveredAsync();
    }

    [Fact]
    public async Task Drops_message_sent_to_an_archived_room()
    {
        var db = await new TestDatabase().SeedSharedRoomAsync();
        await using (var context = db.CreateContext())
        {
            var room = await context.ChatRooms.SingleAsync();
            room.ArchivedAt = SentAt;
            await context.SaveChangesAsync();
        }

        await HandleAsync(db, MessageFrom(db.AcmeUser.Id, db.Acme.Id, db.SharedRoom.Id));

        await using var verify = db.CreateContext();
        Assert.Empty(verify.ChatMessages);
        await AssertNothingDeliveredAsync();
    }

    [Fact]
    public async Task Redelivery_stores_once_but_delivers_again()
    {
        var db = await new TestDatabase().SeedSharedRoomAsync();
        var message = MessageFrom(db.AcmeUser.Id, db.Acme.Id, db.SharedRoom.Id);

        await HandleAsync(db, message);
        await HandleAsync(db, message);

        await using var context = db.CreateContext();
        Assert.Single(context.ChatMessages);
        await _broadcaster.Received(2).BroadcastAsync(message.ToDto(), Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>());
    }

    private async Task HandleAsync(TestDatabase db, ChatMessageSent message)
    {
        await using var context = db.CreateContext();
        var handler = new PersistChatMessageHandler(
            context, new ChatAccessRules(context), _broadcaster, NullLogger<PersistChatMessageHandler>.Instance);
        await handler.HandleAsync(message, CancellationToken.None);
    }

    private Task AssertNothingDeliveredAsync() =>
        _broadcaster.DidNotReceiveWithAnyArgs().BroadcastAsync(default!, default!, default);

    private static ChatMessageSent MessageFrom(Guid userId, Guid organizationId, Guid roomId) =>
        new(Guid.CreateVersion7(), roomId, organizationId, userId, "sender", $"hello from {userId}", SentAt);
}
