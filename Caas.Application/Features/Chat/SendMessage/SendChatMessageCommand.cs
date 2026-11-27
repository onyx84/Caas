using MediatR;

namespace Caas.Application.Features.Chat.SendMessage;

public sealed record SendChatMessageCommand(
    Guid SenderUserId,
    string SenderUserName,
    Guid SenderOrganizationId,
    Guid ChatRoomId,
    string? Content) : IRequest<SendChatMessageResult>;

public sealed record SendChatMessageResult(Guid? ChatRoomId, Guid? MessageId, string? Error)
{
    public bool IsAccepted => Error is null;

    public static SendChatMessageResult Accepted(Guid chatRoomId, Guid messageId) => new(chatRoomId, messageId, null);
    public static SendChatMessageResult Rejected(string error) => new(null, null, error);
}
