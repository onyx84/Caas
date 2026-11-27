using Caas.Domain.Entities;
using Caas.Infrastructure.Data.Seeding;
using Caas.Tests.TestSupport;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Caas.Tests.Infrastructure;

public class DevelopmentDataSeederTests : IAsyncLifetime
{
    private const string SeedPassword = "Seed-Passw0rd!";
    private readonly AuthTestHost _host = new(SeedPassword);

    public Task InitializeAsync() => Task.CompletedTask;
    public Task DisposeAsync() => _host.DisposeAsync().AsTask();

    [Fact]
    public async Task Seeds_two_organizations_with_two_users_in_the_first_and_one_in_the_second()
    {
        await SeedAsync();

        var organizations = await _host.QueryAsync(db => db.Organizations.Select(x => x.Name).OrderBy(x => x).ToListAsync());
        var users = await _host.QueryAsync(db => db.Users.ToListAsync());
        var usersPerOrganization = users
            .GroupBy(x => x.OrganizationId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.UserName).Order().ToList());

        Assert.Equal(["Acme Corporation", "Globex Corporation"], organizations);
        Assert.Equal(["alice", "bob"], usersPerOrganization[SeedData.Acme.Id]);
        Assert.Equal(["carol"], usersPerOrganization[SeedData.Globex.Id]);
    }

    [Fact]
    public async Task Seeded_users_can_sign_in_with_the_configured_password()
    {
        await SeedAsync();

        var passwordAccepted = await _host.WithScopeAsync(async provider =>
        {
            var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
            var carol = await userManager.FindByNameAsync(SeedData.Carol.UserName);
            return await userManager.CheckPasswordAsync(carol!, SeedPassword);
        });

        Assert.True(passwordAccepted);
    }

    [Fact]
    public async Task Running_twice_does_not_duplicate_data()
    {
        await SeedAsync();
        await SeedAsync();

        Assert.Equal(2, await _host.QueryAsync(db => db.Organizations.CountAsync()));
        Assert.Equal(3, await _host.QueryAsync(db => db.Users.CountAsync()));
        Assert.Equal(1, await _host.QueryAsync(db => db.ChatRooms.CountAsync()));
        Assert.Equal(3, await _host.QueryAsync(db => db.ChatRoomMembers.CountAsync()));
        Assert.Equal(1, await _host.QueryAsync(db => db.OrganizationExternalUsers.CountAsync()));
    }

    [Fact]
    public async Task Seeds_carol_as_an_external_user_of_acme()
    {
        await SeedAsync();

        var grant = await _host.QueryAsync(db => db.OrganizationExternalUsers.SingleAsync());
        Assert.Equal((SeedData.Acme.Id, SeedData.Carol.Id), (grant.OrganizationId, grant.UserId));
    }

    [Fact]
    public async Task Manually_revoked_external_user_is_not_re_seeded()
    {
        await SeedAsync();
        await _host.QueryAsync(async db =>
        {
            db.OrganizationExternalUsers.Remove(await db.OrganizationExternalUsers.SingleAsync());
            return await db.SaveChangesAsync();
        });

        await SeedAsync();

        Assert.Equal(0, await _host.QueryAsync(db => db.OrganizationExternalUsers.CountAsync()));
    }

    [Fact]
    public async Task Seeds_a_room_shared_by_both_organizations_with_all_users_as_members()
    {
        await SeedAsync();

        var room = await _host.QueryAsync(db => db.ChatRooms
            .Include(x => x.Organizations)
            .Include(x => x.Members)
            .SingleAsync());

        Assert.Equal(SeedData.SharedRoom.Id, room.Id);
        Assert.Equal(
            [SeedData.Acme.Id, SeedData.Globex.Id],
            room.Organizations.Select(x => x.OrganizationId).Order());
        Assert.Equal(
            [SeedData.Alice.Id, SeedData.Bob.Id, SeedData.Carol.Id],
            room.Members.Select(x => x.UserId).Order());
    }

    private Task SeedAsync() =>
        _host.WithScopeAsync(async provider =>
        {
            await provider.GetRequiredService<DevelopmentDataSeeder>().SeedAsync();
            return true;
        });
}
