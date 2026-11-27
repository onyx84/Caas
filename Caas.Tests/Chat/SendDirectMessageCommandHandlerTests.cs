using Caas.Application.Features.Chat;
using Caas.Application.Features.Chat.SendDirectMessage;
using Caas.Application.Features.Chat.SendMessage;
using Caas.Domain.Entities;
using Caas.Tests.TestSupport;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NSubstitute;

namespace Caas.Tests.Chat;

public class SendDirectMessageCommandHandlerTests : IAsyncLifetime
{
    private readonly ISender _sender = Substitute.For<ISender>();
    private TestDatabase _db = null!;
    private ApplicationUser _alice = null!; // Acme
    private ApplicationUser _anne = null!;  // Acme
    private ApplicationUser _bob = null!;   // Globex, no grant

    public async Task InitializeAsync()
    {
        _db = await new TestDatabase().SeedSharedRoomAsync();
        _alice = _db.AcmeUser;
        _bob = _db.GlobexUser;
        _anne = await _db.AddUserAsync("anne", _db.Acme);

        _sender.Send(Arg.Any<SendChatMessageCommand>(), Arg.Any<CancellationToken>())
            .Returns(call => SendChatMessageResult.Accepted(call.Arg<SendChatMessageCommand>().ChatRoomId, Guid.NewGuid()));
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task First_message_creates_the_direct_room_with_both_contacts()
    {
        var result = await SendAsync(_alice, _anne, "hi anne");

        Assert.True(result.IsAccepted);
        var room = await FindDirectRoomAsync(_alice, _anne);
        Assert.Equal(result.ChatRoomId, room!.Id);
        Assert.Equal(ChatRoomType.Direct, room.Type);
        Assert.Equal(new[] { _alice.Id, _anne.Id }.Order(), room.Members.Select(m => m.UserId).Order());
        await _sender.Received(1).Send(
            new SendChatMessageCommand(_alice.Id, "alice", _alice.OrganizationId, room.Id, "hi anne"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Later_messages_from_either_side_reuse_the_same_room()
    {
        var first = await SendAsync(_alice, _anne, "hi anne");
        var reply = await SendAsync(_anne, _alice, "hi alice");

        Assert.Equal(first.ChatRoomId, reply.ChatRoomId);
        await using var context = _db.CreateContext();
        Assert.Equal(1, await context.ChatRooms.CountAsync(r => r.Type == ChatRoomType.Direct));
    }

    [Fact]
    public async Task Unreachable_user_is_rejected_and_no_room_is_created()
    {
        var result = await SendAsync(_alice, _bob, "hi bob");

        Assert.Equal(ChatAccessRules.UserUnreachable, result.Error);
        Assert.Null(await FindDirectRoomAsync(_alice, _bob));
    }

    [Fact]
    public async Task Externally_granted_user_can_be_messaged()
    {
        await _db.GrantExternalAccessAsync(_db.Acme, _bob);

        var result = await SendAsync(_alice, _bob, "welcome bob");

        Assert.True(result.IsAccepted);
    }

    [Theory]
    [InlineData("   ", "content is required.")]
    [InlineData(null, "content is required.")]
    public async Task Invalid_first_message_leaves_no_empty_room(string? content, string expectedError)
    {
        var result = await SendAsync(_alice, _anne, content);

        Assert.Equal(expectedError, result.Error);
        Assert.Null(await FindDirectRoomAsync(_alice, _anne));
    }

    [Fact]
    public async Task Messaging_yourself_is_rejected()
    {
        var result = await SendAsync(_alice, _alice, "note to self");

        Assert.Equal("You cannot message yourself.", result.Error);
    }

    private async Task<SendChatMessageResult> SendAsync(ApplicationUser from, ApplicationUser to, string? content)
    {
        await using var context = _db.CreateContext();
        var handler = new SendDirectMessageCommandHandler(context, new ChatAccessRules(context), _sender);
        return await handler.Handle(
            new SendDirectMessageCommand(from.Id, from.UserName!, from.OrganizationId, to.Id, content),
            CancellationToken.None);
    }

    private async Task<ChatRoom?> FindDirectRoomAsync(ApplicationUser a, ApplicationUser b)
    {
        await using var context = _db.CreateContext();
        var key = ChatRoom.DirectKeyFor(a.Id, b.Id);
        return await context.ChatRooms.Include(r => r.Members).SingleOrDefaultAsync(r => r.DirectKey == key);
    }
}
