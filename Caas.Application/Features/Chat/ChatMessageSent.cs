using Caas.Abstractions.Chat;

namespace Caas.Application.Features.Chat;

/// <summary>Published when a user sends a message to a room; consumed to persist and then deliver it.</summary>
public sealed record ChatMessageSent(
    Guid MessageId,
    Guid ChatRoomId,
    Guid SenderOrganizationId,
    Guid SenderUserId,
    string SenderUserName,
    string Content,
    DateTime SentAt)
{
    public const string RoutingKey = "chat.message.sent";

    public ChatMessageDto ToDto() =>
        new(MessageId, ChatRoomId, SenderUserId, SenderUserName, SenderOrganizationId, Content, SentAt);
}
