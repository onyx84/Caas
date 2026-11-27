using Caas.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Caas.Abstractions.Data;

public interface IApplicationDbContext
{
    DbSet<ApplicationUser> Users { get; }
    DbSet<Organization> Organizations { get; }
    DbSet<ChatRoom> ChatRooms { get; }
    DbSet<ChatRoomOrganization> ChatRoomOrganizations { get; }
    DbSet<ChatRoomMember> ChatRoomMembers { get; }
    DbSet<ChatMessage> ChatMessages { get; }
    DbSet<OrganizationExternalUser> OrganizationExternalUsers { get; }
    DbSet<RefreshToken> RefreshTokens { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
