using Caas.Abstractions.Chat;
using Caas.Abstractions.Data;
using Caas.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Caas.Application.Features.Chat.GetRoomMessages;

/// <summary>
/// Keyset pagination on (SentAt, Id). Messages sharing the cursor's timestamp are included rather than risk
/// skipping one, so a page may repeat a message the client already has; clients de-duplicate by message id.
/// An unknown cursor is ignored.
/// </summary>
public sealed class GetRoomMessagesQueryHandler(IApplicationDbContext dbContext)
    : IRequestHandler<GetRoomMessagesQuery, IReadOnlyList<ChatMessageDto>?>
{
    public async Task<IReadOnlyList<ChatMessageDto>?> Handle(GetRoomMessagesQuery request, CancellationToken cancellationToken)
    {
        if (!await IsMemberAsync(request, cancellationToken))
            return null;

        var messages = dbContext.ChatMessages.AsNoTracking().Where(m => m.ChatRoomId == request.ChatRoomId);

        if (await FindCursorAsync(request.ChatRoomId, request.AfterMessageId, cancellationToken) is { } after)
            messages = messages.Where(m => m.CreatedAt > after.SentAt || (m.CreatedAt == after.SentAt && m.Id != after.Id));

        if (await FindCursorAsync(request.ChatRoomId, request.BeforeMessageId, cancellationToken) is { } before)
            messages = messages.Where(m => m.CreatedAt < before.SentAt || (m.CreatedAt == before.SentAt && m.Id != before.Id));

        return request.AfterMessageId is null
            ? await NewestFirstPageAsync(messages, request.PageSize, cancellationToken)
            : await OldestFirstPageAsync(messages, request.PageSize, cancellationToken);
    }

    private static async Task<IReadOnlyList<ChatMessageDto>> OldestFirstPageAsync(
        IQueryable<ChatMessage> messages, int pageSize, CancellationToken cancellationToken) =>
        await ToDtos(messages.OrderBy(m => m.CreatedAt).ThenBy(m => m.Id).Take(pageSize))
            .ToListAsync(cancellationToken);

    private static async Task<IReadOnlyList<ChatMessageDto>> NewestFirstPageAsync(
        IQueryable<ChatMessage> messages, int pageSize, CancellationToken cancellationToken)
    {
        var newest = await ToDtos(messages.OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id).Take(pageSize))
            .ToListAsync(cancellationToken);
        newest.Reverse();
        return newest;
    }

    private static IQueryable<ChatMessageDto> ToDtos(IQueryable<ChatMessage> messages) =>
        messages.Select(m => new ChatMessageDto(
            m.Id, m.ChatRoomId, m.SenderUserId, m.Sender.UserName!, m.SenderOrganizationId, m.Content, m.CreatedAt));

    private Task<bool> IsMemberAsync(GetRoomMessagesQuery request, CancellationToken cancellationToken) =>
        dbContext.ChatRoomMembers.AnyAsync(member =>
                member.ChatRoomId == request.ChatRoomId &&
                member.UserId == request.UserId &&
                member.ChatRoom.DeletedAt == null,
            cancellationToken);

    private async Task<MessageCursor?> FindCursorAsync(Guid chatRoomId, Guid? messageId, CancellationToken cancellationToken) =>
        messageId is null
            ? null
            : await dbContext.ChatMessages
                .IgnoreQueryFilters()
                .Where(m => m.Id == messageId && m.ChatRoomId == chatRoomId)
                .Select(m => new MessageCursor(m.Id, m.CreatedAt))
                .SingleOrDefaultAsync(cancellationToken);

    private sealed record MessageCursor(Guid Id, DateTime SentAt);
}
