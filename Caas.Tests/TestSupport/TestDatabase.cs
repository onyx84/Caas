using Caas.Domain.Entities;
using Caas.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Caas.Tests.TestSupport;

/// <summary>An isolated in-memory database seeded with one room shared by two organizations.</summary>
internal sealed class TestDatabase
{
    private readonly DbContextOptions<ApplicationDbContext> _options;

    public TestDatabase(TimeProvider? timeProvider = null)
    {
        _options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(new AuditingInterceptor(timeProvider ?? new FixedTimeProvider()))
            .Options;
    }

    public Organization Acme { get; } = new() { Id = Guid.NewGuid(), Name = "Acme" };
    public Organization Globex { get; } = new() { Id = Guid.NewGuid(), Name = "Globex" };
    public ApplicationUser AcmeUser { get; private set; } = null!;
    public ApplicationUser GlobexUser { get; private set; } = null!;
    public ChatRoom SharedRoom { get; private set; } = null!;

    public ApplicationDbContext CreateContext() => new(_options);

    public async Task<TestDatabase> SeedSharedRoomAsync()
    {
        AcmeUser = NewUser("alice", Acme);
        GlobexUser = NewUser("bob", Globex);
        SharedRoom = new ChatRoom { Id = Guid.NewGuid(), Name = "Acme x Globex" };

        await using var context = CreateContext();
        context.Organizations.AddRange(Acme, Globex);
        context.Users.AddRange(AcmeUser, GlobexUser);
        context.ChatRooms.Add(SharedRoom);
        context.ChatRoomOrganizations.AddRange(
            new ChatRoomOrganization { ChatRoomId = SharedRoom.Id, OrganizationId = Acme.Id },
            new ChatRoomOrganization { ChatRoomId = SharedRoom.Id, OrganizationId = Globex.Id });
        context.ChatRoomMembers.AddRange(
            new ChatRoomMember { ChatRoomId = SharedRoom.Id, UserId = AcmeUser.Id },
            new ChatRoomMember { ChatRoomId = SharedRoom.Id, UserId = GlobexUser.Id });
        await context.SaveChangesAsync();

        return this;
    }

    public async Task<ApplicationUser> AddUserAsync(string userName, Organization organization)
    {
        var user = NewUser(userName, organization);
        await using var context = CreateContext();
        if (!await context.Organizations.AnyAsync(x => x.Id == organization.Id))
            context.Organizations.Add(organization);
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user;
    }

    public async Task GrantExternalAccessAsync(Organization organization, ApplicationUser user)
    {
        await using var context = CreateContext();
        context.OrganizationExternalUsers.Add(new OrganizationExternalUser { OrganizationId = organization.Id, UserId = user.Id });
        await context.SaveChangesAsync();
    }

    public async Task RevokeExternalAccessAsync(Organization organization, ApplicationUser user)
    {
        await using var context = CreateContext();
        context.OrganizationExternalUsers.Remove(
            await context.OrganizationExternalUsers.SingleAsync(x => x.OrganizationId == organization.Id && x.UserId == user.Id));
        await context.SaveChangesAsync();
    }

    public async Task<ChatRoom> AddDirectRoomAsync(ApplicationUser userA, ApplicationUser userB)
    {
        var room = ChatRoom.CreateDirect(userA.Id, userB.Id);
        await using var context = CreateContext();
        context.ChatRooms.Add(room);
        await context.SaveChangesAsync();
        return room;
    }

    public async Task ArchiveAsync(ChatRoom room)
    {
        await using var context = CreateContext();
        (await context.ChatRooms.SingleAsync(x => x.Id == room.Id)).ArchivedAt = DateTime.UtcNow;
        await context.SaveChangesAsync();
    }

    private static ApplicationUser NewUser(string userName, Organization organization) =>
        new() { Id = Guid.NewGuid(), UserName = userName, OrganizationId = organization.Id };
}
