using Caas.Abstractions.Data;
using Caas.Application.Features.Chat.SendMessage;
using Caas.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Caas.Application.Features.Chat.SendDirectMessage;

/// <summary>
/// Resolves (or on the first message creates) the direct room for the pair, then sends through
/// <see cref="SendChatMessageCommand"/> so validation, access rules and publishing stay in one place.
/// </summary>
public sealed class SendDirectMessageCommandHandler(
    IApplicationDbContext dbContext,
    ChatAccessRules accessRules,
    ISender sender) : IRequestHandler<SendDirectMessageCommand, SendChatMessageResult>
{
    public async Task<SendChatMessageResult> Handle(SendDirectMessageCommand request, CancellationToken cancellationToken)
    {
        // Validate before creating anything, so a rejected first message leaves no empty room behind.
        if (ChatMessageContent.Validate(request.Content) is { } contentError)
            return SendChatMessageResult.Rejected(contentError);

        if (request.RecipientUserId == request.SenderUserId)
            return SendChatMessageResult.Rejected("You cannot message yourself.");

        if (!await accessRules.CanReachAsync(request.SenderUserId, request.SenderOrganizationId, request.RecipientUserId, cancellationToken))
            return SendChatMessageResult.Rejected(ChatAccessRules.UserUnreachable);

        var chatRoomId = await GetOrCreateDirectRoomAsync(request.SenderUserId, request.RecipientUserId, cancellationToken);

        return await sender.Send(
            new SendChatMessageCommand(request.SenderUserId, request.SenderUserName, request.SenderOrganizationId, chatRoomId, request.Content),
            cancellationToken);
    }

    private async Task<Guid> GetOrCreateDirectRoomAsync(Guid senderUserId, Guid recipientUserId, CancellationToken cancellationToken)
    {
        var directKey = ChatRoom.DirectKeyFor(senderUserId, recipientUserId);
        if (await FindDirectRoomAsync(directKey, cancellationToken) is { } existingRoomId)
            return existingRoomId;

        var room = ChatRoom.CreateDirect(senderUserId, recipientUserId);
        dbContext.ChatRooms.Add(room);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return room.Id;
        }
        catch (DbUpdateException)
        {
            // Both users sent their first message at the same moment; the unique key let only one room in.
            dbContext.ChatRooms.Remove(room);
            if (await FindDirectRoomAsync(directKey, cancellationToken) is { } concurrentRoomId)
                return concurrentRoomId;

            throw;
        }
    }

    private Task<Guid?> FindDirectRoomAsync(string directKey, CancellationToken cancellationToken) =>
        dbContext.ChatRooms
            .Where(room => room.DirectKey == directKey)
            .Select(room => (Guid?)room.Id)
            .SingleOrDefaultAsync(cancellationToken);
}
