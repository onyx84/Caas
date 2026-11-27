using Caas.Abstractions.Messaging;
using Caas.Application.Features.Chat;
using Caas.Application.Features.Chat.SendMessage;
using Caas.Domain.Entities;
using Caas.Tests.TestSupport;
using NSubstitute;

namespace Caas.Tests.Chat;

public class SendChatMessageCommandHandlerTests : IAsyncLifetime
{
    private static readonly Guid AnyRoomId = Guid.NewGuid();

    private readonly IMessagePublisher _publisher = Substitute.For<IMessagePublisher>();
    private TestDatabase _db = null!;

    public async Task InitializeAsync() => _db = await new TestDatabase().SeedSharedRoomAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Publishes_message_stamped_with_the_sender()
    {
        var alice = _db.AcmeUser;

        var result = await SendAsync(alice, _db.SharedRoom.Id, "  hi there  ");

        Assert.True(result.IsAccepted);
        Assert.Equal(_db.SharedRoom.Id, result.ChatRoomId);
        await _publisher.Received(1).PublishAsync(
            Arg.Is<ChatMessageSent>(m =>
                m.MessageId == result.MessageId &&
                m.ChatRoomId == _db.SharedRoom.Id &&
                m.SenderUserId == alice.Id &&
                m.SenderUserName == "alice" &&
                m.SenderOrganizationId == alice.OrganizationId &&
                m.Content == "hi there" &&
                m.SentAt == FixedTimeProvider.DefaultNow.UtcDateTime),
            ChatMessageSent.RoutingKey,
            Arg.Any<CancellationToken>());
    }

    [Theory]
    [MemberData(nameof(InvalidMessages))]
    public async Task Rejects_invalid_messages_without_publishing(Guid roomId, string? content, string expectedError)
    {
        var result = await SendAsync(_db.AcmeUser, roomId, content);

        await AssertRejectedAsync(result, expectedError);
    }

    public static TheoryData<Guid, string?, string> InvalidMessages() => new()
    {
        { Guid.Empty, "hi", "chatRoomId is required." },
        { AnyRoomId, null, "content is required." },
        { AnyRoomId, "   ", "content is required." },
        {
            AnyRoomId,
            new string('x', ChatMessage.MaxContentLength + 1),
            $"content cannot exceed {ChatMessage.MaxContentLength} characters."
        }
    };

    [Fact]
    public async Task Rejects_a_sender_who_is_not_a_room_member()
    {
        var outsider = await _db.AddUserAsync("mallory", _db.Acme);

        var result = await SendAsync(outsider, _db.SharedRoom.Id, "hi");

        await AssertRejectedAsync(result, ChatAccessRules.RoomNotFound);
    }

    [Fact]
    public async Task Rejects_messages_to_an_archived_room()
    {
        await _db.ArchiveAsync(_db.SharedRoom);

        var result = await SendAsync(_db.AcmeUser, _db.SharedRoom.Id, "hi");

        await AssertRejectedAsync(result, ChatAccessRules.RoomArchived);
    }

    private async Task<SendChatMessageResult> SendAsync(ApplicationUser sender, Guid roomId, string? content)
    {
        await using var context = _db.CreateContext();
        var handler = new SendChatMessageCommandHandler(_publisher, new ChatAccessRules(context), new FixedTimeProvider());
        return await handler.Handle(
            new SendChatMessageCommand(sender.Id, sender.UserName!, sender.OrganizationId, roomId, content),
            CancellationToken.None);
    }

    private async Task AssertRejectedAsync(SendChatMessageResult result, string expectedError)
    {
        Assert.False(result.IsAccepted);
        Assert.Equal(expectedError, result.Error);
        await _publisher.DidNotReceiveWithAnyArgs().PublishAsync<ChatMessageSent>(default!, default!, default);
    }
}
