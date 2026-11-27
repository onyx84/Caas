using Caas.Abstractions.Messaging;
using MediatR;

namespace Caas.Application.Features.Chat.SendMessage;

/// <summary>
/// Validates an outgoing message and the sender's right to post, then publishes it for asynchronous
/// persistence and delivery. Checking here gives the sender an immediate reason instead of a silent drop.
/// </summary>
public sealed class SendChatMessageCommandHandler(
    IMessagePublisher publisher,
    ChatAccessRules accessRules,
    TimeProvider timeProvider) : IRequestHandler<SendChatMessageCommand, SendChatMessageResult>
{
    public async Task<SendChatMessageResult> Handle(SendChatMessageCommand request, CancellationToken cancellationToken)
    {
        if (request.ChatRoomId == Guid.Empty)
            return SendChatMessageResult.Rejected("chatRoomId is required.");

        if (ChatMessageContent.Validate(request.Content) is { } contentError)
            return SendChatMessageResult.Rejected(contentError);

        if (await accessRules.GetPostingErrorAsync(request.SenderUserId, request.SenderOrganizationId, request.ChatRoomId, cancellationToken)
            is { } accessError)
            return SendChatMessageResult.Rejected(accessError);

        var message = new ChatMessageSent(
            Guid.CreateVersion7(),
            request.ChatRoomId,
            request.SenderOrganizationId,
            request.SenderUserId,
            request.SenderUserName,
            request.Content!.Trim(),
            timeProvider.GetUtcNow().UtcDateTime);

        await publisher.PublishAsync(message, ChatMessageSent.RoutingKey, cancellationToken);
        return SendChatMessageResult.Accepted(message.ChatRoomId, message.MessageId);
    }
}
