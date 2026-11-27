using Caas.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Caas.Infrastructure.Data.Seeding;

/// <summary>Idempotently inserts <see cref="SeedData"/>; anything that already exists is left untouched.</summary>
public sealed class DevelopmentDataSeeder(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    IOptions<SeedOptions> options,
    ILogger<DevelopmentDataSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await SeedOrganizationsAsync(cancellationToken);
        await SeedUsersAsync();
        await SeedRoomsAsync(cancellationToken);
        await SeedExternalUsersAsync(cancellationToken);
    }

    // Removed (soft-deleted) grants count as existing, so a manual revocation survives restarts.
    private async Task SeedExternalUsersAsync(CancellationToken cancellationToken)
    {
        var existing = await dbContext.OrganizationExternalUsers
            .IgnoreQueryFilters()
            .Select(x => new SeedExternalUser(x.OrganizationId, x.UserId))
            .ToListAsync(cancellationToken);

        var missing = SeedData.ExternalUsers.Except(existing).ToList();
        if (missing.Count == 0) return;

        dbContext.OrganizationExternalUsers.AddRange(missing.Select(seed => new OrganizationExternalUser
        {
            OrganizationId = seed.OrganizationId,
            UserId = seed.UserId
        }));
        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seeded {Count} external organization user(s).", missing.Count);
    }

    private async Task SeedRoomsAsync(CancellationToken cancellationToken)
    {
        var existingIds = await dbContext.ChatRooms
            .IgnoreQueryFilters()
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        var missing = SeedData.Rooms.Where(seed => !existingIds.Contains(seed.Id)).ToList();
        if (missing.Count == 0) return;

        dbContext.ChatRooms.AddRange(missing.Select(seed => new ChatRoom
        {
            Id = seed.Id,
            Name = seed.Name,
            Organizations = seed.OrganizationIds.Select(id => new ChatRoomOrganization { OrganizationId = id }).ToList(),
            Members = seed.MemberUserIds.Select(id => new ChatRoomMember { UserId = id }).ToList()
        }));
        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seeded {Count} chat room(s).", missing.Count);
    }

    private async Task SeedOrganizationsAsync(CancellationToken cancellationToken)
    {
        var existingIds = await dbContext.Organizations
            .IgnoreQueryFilters()
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        var missing = SeedData.Organizations.Where(seed => !existingIds.Contains(seed.Id)).ToList();
        if (missing.Count == 0) return;

        dbContext.Organizations.AddRange(missing.Select(seed => new Organization { Id = seed.Id, Name = seed.Name }));
        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seeded {Count} organization(s).", missing.Count);
    }

    private async Task SeedUsersAsync()
    {
        foreach (var seed in SeedData.Users)
        {
            if (await userManager.FindByIdAsync(seed.Id.ToString()) is not null) continue;

            await CreateUserAsync(seed);
            logger.LogInformation("Seeded user {UserName}.", seed.UserName);
        }
    }

    private async Task CreateUserAsync(SeedUser seed)
    {
        var password = options.Value.UserPassword;
        if (string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException($"Configure '{SeedOptions.SectionName}:UserPassword' to seed development users.");

        var user = new ApplicationUser
        {
            Id = seed.Id,
            UserName = seed.UserName,
            Email = seed.Email,
            EmailConfirmed = true,
            OrganizationId = seed.OrganizationId
        };

        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
            throw new InvalidOperationException(
                $"Seeding user '{seed.UserName}' failed: {string.Join(" ", result.Errors.Select(e => e.Description))}");
    }
}
