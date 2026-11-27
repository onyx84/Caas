using Caas.Application.Features.Chat;
using Caas.Domain.Entities;
using Caas.Tests.TestSupport;

namespace Caas.Tests.Chat;

public class ChatAccessRulesTests : IAsyncLifetime
{
    private TestDatabase _db = null!;
    private ApplicationUser _alice = null!; // Acme
    private ApplicationUser _anne = null!;  // Acme
    private ApplicationUser _bob = null!;   // Globex

    public async Task InitializeAsync()
    {
        _db = await new TestDatabase().SeedSharedRoomAsync();
        _alice = _db.AcmeUser;
        _bob = _db.GlobexUser;
        _anne = await _db.AddUserAsync("anne", _db.Acme);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Members_of_the_same_organization_reach_each_other()
    {
        Assert.True(await CanReachAsync(_alice, _anne));
        Assert.True(await CanReachAsync(_anne, _alice));
    }

    [Fact]
    public async Task Users_of_different_organizations_cannot_reach_each_other_without_a_grant()
    {
        Assert.False(await CanReachAsync(_alice, _bob));
        Assert.False(await CanReachAsync(_bob, _alice));
    }

    [Fact]
    public async Task External_grant_works_in_both_directions_for_the_whole_organization()
    {
        await _db.GrantExternalAccessAsync(_db.Acme, _bob);

        Assert.True(await CanReachAsync(_alice, _bob));
        Assert.True(await CanReachAsync(_bob, _alice));
        Assert.True(await CanReachAsync(_bob, _anne));
    }

    [Fact]
    public async Task Revoked_grant_removes_reachability()
    {
        await _db.GrantExternalAccessAsync(_db.Acme, _bob);
        await _db.RevokeExternalAccessAsync(_db.Acme, _bob);

        Assert.False(await CanReachAsync(_alice, _bob));
        Assert.False(await CanReachAsync(_bob, _alice));
    }

    [Fact]
    public async Task Member_may_post_in_an_active_group_room_across_organizations()
    {
        Assert.Null(await PostingErrorAsync(_bob, _db.SharedRoom));
    }

    [Fact]
    public async Task Non_member_may_not_post()
    {
        Assert.Equal(ChatAccessRules.RoomNotFound, await PostingErrorAsync(_anne, _db.SharedRoom));
    }

    [Fact]
    public async Task Nobody_may_post_in_an_archived_room()
    {
        await _db.ArchiveAsync(_db.SharedRoom);

        Assert.Equal(ChatAccessRules.RoomArchived, await PostingErrorAsync(_alice, _db.SharedRoom));
    }

    [Fact]
    public async Task Direct_room_becomes_read_only_once_the_contact_is_unreachable()
    {
        await _db.GrantExternalAccessAsync(_db.Acme, _bob);
        var direct = await _db.AddDirectRoomAsync(_alice, _bob);
        Assert.Null(await PostingErrorAsync(_alice, direct));

        await _db.RevokeExternalAccessAsync(_db.Acme, _bob);

        Assert.Equal(ChatAccessRules.ContactUnreachable, await PostingErrorAsync(_alice, direct));
        Assert.Equal(ChatAccessRules.ContactUnreachable, await PostingErrorAsync(_bob, direct));
    }

    private async Task<bool> CanReachAsync(ApplicationUser from, ApplicationUser to)
    {
        await using var context = _db.CreateContext();
        return await new ChatAccessRules(context).CanReachAsync(from.Id, from.OrganizationId, to.Id, CancellationToken.None);
    }

    private async Task<string?> PostingErrorAsync(ApplicationUser user, ChatRoom room)
    {
        await using var context = _db.CreateContext();
        return await new ChatAccessRules(context).GetPostingErrorAsync(user.Id, user.OrganizationId, room.Id, CancellationToken.None);
    }
}
