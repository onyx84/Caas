using Caas.Abstractions.Chat;
using Caas.Abstractions.Data;
using Caas.Abstractions.Messaging;
using Caas.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Caas.Application.Features.Chat.PersistMessage;

/// <summary>
/// Stores a sent message if the sender may still post, marks it read for the sender, then delivers it to every
/// room member's live connections. Safe to run more than once per message: a redelivery skips the insert but
/// delivers again, so a crash between saving and delivering cannot lose the live update (clients de-duplicate by id).
/// Delivering per member rather than per joined group means rooms created after a user connected still reach them.
/// </summary>
public sealed class PersistChatMessageHandler(
    IApplicationDbContext dbContext,
    ChatAccessRules accessRules,
    IChatBroadcaster broadcaster,
    ILogger<PersistChatMessageHandler> logger) : IMessageHandler<ChatMessageSent>
{
    public async Task HandleAsync(ChatMessageSent message, CancellationToken cancellationToken)
    {
        if (await IsAlreadyStoredAsync(message.MessageId, cancellationToken))
        {
            logger.LogDebug("Message {MessageId} already stored; delivering again.", message.MessageId);
        }
        else if (await accessRules.GetPostingErrorAsync(message.SenderUserId, message.SenderOrganizationId, message.ChatRoomId, cancellationToken)
                 is { } accessError)
        {
            logger.LogWarning("Message {MessageId} from user {UserId} to room {ChatRoomId} dropped: {Reason}",
                message.MessageId, message.SenderUserId, message.ChatRoomId, accessError);
            return;
        }
        else
        {
            await StoreAsync(message, cancellationToken);
        }

        var recipientUserIds = await dbContext.ChatRoomMembers
            .Where(member => member.ChatRoomId == message.ChatRoomId)
            .Select(member => member.UserId)
            .ToListAsync(cancellationToken);

        await broadcaster.BroadcastAsync(message.ToDto(), recipientUserIds, cancellationToken);
    }

    private async Task StoreAsync(ChatMessageSent message, CancellationToken cancellationToken)
    {
        dbContext.ChatMessages.Add(new ChatMessage
        {
            Id = message.MessageId,
            ChatRoomId = message.ChatRoomId,
            SenderUserId = message.SenderUserId,
            SenderOrganizationId = message.SenderOrganizationId,
            Content = message.Content,
            CreatedAt = message.SentAt,
            CreatedBy = message.SenderUserId
        });

        // Your own message never counts as unread.
        var sender = await dbContext.ChatRoomMembers.SingleAsync(
            member => member.ChatRoomId == message.ChatRoomId && member.UserId == message.SenderUserId,
            cancellationToken);
        sender.MarkReadUpTo(message.SentAt);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private Task<bool> IsAlreadyStoredAsync(Guid messageId, CancellationToken cancellationToken) =>
        dbContext.ChatMessages
            .IgnoreQueryFilters()
            .AnyAsync(x => x.Id == messageId, cancellationToken);
}
