using Caas.Application.Features.Auth;
using Caas.Application.Features.Auth.GetCurrentUser;
using Caas.Application.Features.Auth.Login;
using Caas.Application.Features.Auth.Logout;
using Caas.Application.Features.Auth.Refresh;
using Caas.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace Caas.Tests.Auth;

public class RefreshAndLogoutTests : IAsyncLifetime
{
    private readonly AuthTestHost _host = new();
    private Caas.Domain.Entities.ApplicationUser _user = null!;
    private AuthTokens _loginTokens = null!;

    public async Task InitializeAsync()
    {
        _user = await _host.CreateUserAsync("alice", organizationName: "Acme");
        _loginTokens = (await _host.SendAsync(new LoginCommand("alice", AuthTestHost.Password)))!;
    }

    public Task DisposeAsync() => _host.DisposeAsync().AsTask();

    [Fact]
    public async Task Refresh_rotates_the_refresh_token()
    {
        var refreshed = await RefreshAsync(_loginTokens.RefreshToken);

        Assert.NotNull(refreshed);
        Assert.NotEqual(_loginTokens.RefreshToken, refreshed.RefreshToken);

        var original = await FindStoredAsync(_loginTokens.RefreshToken);
        var replacement = await FindStoredAsync(refreshed.RefreshToken);
        Assert.NotNull(original.RevokedAt);
        Assert.Equal(replacement.Id, original.ReplacedByTokenId);
        Assert.Null(replacement.RevokedAt);
    }

    [Fact]
    public async Task Reusing_a_rotated_token_is_rejected_and_ends_every_session()
    {
        var refreshed = await RefreshAsync(_loginTokens.RefreshToken);

        var replayed = await RefreshAsync(_loginTokens.RefreshToken);

        Assert.Null(replayed);
        Assert.Null(await RefreshAsync(refreshed!.RefreshToken));
    }

    [Fact]
    public async Task Expired_refresh_token_is_rejected()
    {
        _host.Clock.Now = _host.Clock.Now.Add(AuthTestHost.Jwt.RefreshTokenLifetime).AddMinutes(1);

        Assert.Null(await RefreshAsync(_loginTokens.RefreshToken));
    }

    [Fact]
    public async Task Unknown_refresh_token_is_rejected()
    {
        Assert.Null(await RefreshAsync(RefreshTokenSecret.Generate()));
    }

    [Fact]
    public async Task Logout_revokes_the_refresh_token()
    {
        await _host.SendAsync(new LogoutCommand(_user.Id, _loginTokens.RefreshToken));

        Assert.NotNull((await FindStoredAsync(_loginTokens.RefreshToken)).RevokedAt);
        Assert.Null(await RefreshAsync(_loginTokens.RefreshToken));
    }

    [Fact]
    public async Task Logout_cannot_revoke_another_users_token()
    {
        await _host.SendAsync(new LogoutCommand(Guid.NewGuid(), _loginTokens.RefreshToken));

        Assert.Null((await FindStoredAsync(_loginTokens.RefreshToken)).RevokedAt);
    }

    [Fact]
    public async Task Current_user_includes_the_organization()
    {
        var currentUser = await _host.SendAsync(new GetCurrentUserQuery(_user.Id));

        Assert.Equal(
            new CurrentUserResponse(_user.Id, "alice", "alice@example.test", _user.OrganizationId, "Acme"),
            currentUser);
    }

    private Task<AuthTokens?> RefreshAsync(string refreshToken) =>
        _host.SendAsync(new RefreshTokenCommand(refreshToken));

    private Task<Caas.Domain.Entities.RefreshToken> FindStoredAsync(string rawToken)
    {
        var hash = RefreshTokenSecret.Hash(rawToken);
        return _host.QueryAsync(db => db.RefreshTokens.SingleAsync(x => x.TokenHash == hash));
    }
}
