using Caas.Abstractions.Data;
using Caas.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Caas.Application.Features.Chat;

/// <summary>
/// Who may chat with whom. A user can reach the members of their own organization, external users granted to it,
/// and — when the user is itself an external user of other organizations — those organizations' people too.
/// Grants are symmetric: if Acme grants carol, carol reaches Acme and Acme reaches carol.
/// </summary>
public sealed class ChatAccessRules(IApplicationDbContext dbContext)
{
    public const string RoomNotFound = "Chat room not found.";
    public const string RoomArchived = "This chat room is archived.";
    public const string ContactUnreachable = "You can no longer message this contact.";
    public const string UserUnreachable = "You cannot message this user.";

    public IQueryable<Guid> ReachableUserIds(Guid userId, Guid organizationId)
    {
        var hostOrganizationIds = dbContext.OrganizationExternalUsers
            .Where(grant => grant.UserId == userId)
            .Select(grant => grant.OrganizationId);

        var organizationsInScope = dbContext.Organizations
            .Where(organization => organization.Id == organizationId || hostOrganizationIds.Contains(organization.Id))
            .Select(organization => organization.Id);

        var members = dbContext.Users
            .Where(user => organizationsInScope.Contains(user.OrganizationId))
            .Select(user => user.Id);

        var externalUsers = dbContext.OrganizationExternalUsers
            .Where(grant => organizationsInScope.Contains(grant.OrganizationId))
            .Select(grant => grant.UserId);

        return members.Union(externalUsers).Where(id => id != userId);
    }

    public Task<bool> CanReachAsync(Guid userId, Guid organizationId, Guid otherUserId, CancellationToken cancellationToken) =>
        ReachableUserIds(userId, organizationId).AnyAsync(id => id == otherUserId, cancellationToken);

    /// <returns>Why the user may not post in the room, or null when they may.</returns>
    public async Task<string?> GetPostingErrorAsync(Guid userId, Guid organizationId, Guid chatRoomId, CancellationToken cancellationToken)
    {
        var room = await dbContext.ChatRooms
            .Where(r => r.Id == chatRoomId && r.Members.Any(member => member.UserId == userId))
            .Select(r => new
            {
                r.Type,
                IsArchived = r.ArchivedAt != null,
                OtherMemberId = r.Members.Where(member => member.UserId != userId).Select(member => (Guid?)member.UserId).FirstOrDefault()
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (room is null)
            return RoomNotFound;

        if (room.IsArchived)
            return RoomArchived;

        if (room.Type == ChatRoomType.Direct &&
            (room.OtherMemberId is not { } otherUserId || !await CanReachAsync(userId, organizationId, otherUserId, cancellationToken)))
            return ContactUnreachable;

        return null;
    }
}
