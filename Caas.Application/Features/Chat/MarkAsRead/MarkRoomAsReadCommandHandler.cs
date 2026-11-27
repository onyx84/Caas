using Caas.Abstractions.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Caas.Application.Features.Chat.MarkAsRead;

public sealed class MarkRoomAsReadCommandHandler(IApplicationDbContext dbContext, TimeProvider timeProvider)
    : IRequestHandler<MarkRoomAsReadCommand, bool>
{
    public async Task<bool> Handle(MarkRoomAsReadCommand request, CancellationToken cancellationToken)
    {
        var member = await dbContext.ChatRoomMembers.SingleOrDefaultAsync(
            m => m.ChatRoomId == request.ChatRoomId && m.UserId == request.UserId && m.ChatRoom.DeletedAt == null,
            cancellationToken);

        if (member is null || await ResolveReadAtAsync(request, cancellationToken) is not { } readAt)
            return false;

        member.MarkReadUpTo(readAt);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task<DateTime?> ResolveReadAtAsync(MarkRoomAsReadCommand request, CancellationToken cancellationToken) =>
        request.UpToMessageId is { } messageId
            ? await dbContext.ChatMessages
                .Where(m => m.Id == messageId && m.ChatRoomId == request.ChatRoomId)
                .Select(m => (DateTime?)m.CreatedAt)
                .SingleOrDefaultAsync(cancellationToken)
            : timeProvider.GetUtcNow().UtcDateTime;
}
