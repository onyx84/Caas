using Caas.Abstractions.Auth;
using Caas.Application.Features.Auth;
using Caas.Application.Features.Auth.Login;
using Caas.Infrastructure.Auth;
using Caas.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Caas.Tests.Auth;

public class LoginTests : IAsyncLifetime
{
    private readonly AuthTestHost _host = new();

    public Task InitializeAsync() => Task.CompletedTask;
    public Task DisposeAsync() => _host.DisposeAsync().AsTask();

    [Fact]
    public async Task Issues_an_access_token_the_api_accepts_carrying_user_and_organization()
    {
        var user = await _host.CreateUserAsync("alice");

        var tokens = await _host.SendAsync(new LoginCommand("alice", AuthTestHost.Password));

        Assert.NotNull(tokens);
        var validation = await new JsonWebTokenHandler().ValidateTokenAsync(
            tokens.AccessToken, JwtAuthenticationSetup.CreateValidationParameters(AuthTestHost.Jwt));
        Assert.True(validation.IsValid, validation.Exception?.Message);
        Assert.Equal(user.Id.ToString(), validation.Claims[CaasClaimTypes.UserId]);
        Assert.Equal(user.OrganizationId.ToString(), validation.Claims[CaasClaimTypes.OrganizationId]);
        Assert.Equal("alice", validation.Claims[CaasClaimTypes.UserName]);
        Assert.Equal("Bearer", tokens.TokenType);
    }

    [Fact]
    public async Task Stores_only_the_hash_of_the_refresh_token()
    {
        await _host.CreateUserAsync("alice");

        var tokens = await _host.SendAsync(new LoginCommand("alice", AuthTestHost.Password));

        var stored = await _host.QueryAsync(db => db.RefreshTokens.SingleAsync());
        Assert.NotEqual(tokens!.RefreshToken, stored.TokenHash);
        Assert.Equal(RefreshTokenSecret.Hash(tokens.RefreshToken), stored.TokenHash);
        Assert.Equal(tokens.RefreshTokenExpiresAt, stored.ExpiresAt);
    }

    [Fact]
    public async Task Accepts_email_as_the_login_name()
    {
        await _host.CreateUserAsync("alice");

        var tokens = await _host.SendAsync(new LoginCommand("alice@example.test", AuthTestHost.Password));

        Assert.NotNull(tokens);
    }

    [Theory]
    [InlineData("alice", "wrong-password")]
    [InlineData("nobody", AuthTestHost.Password)]
    public async Task Rejects_invalid_credentials(string userName, string password)
    {
        await _host.CreateUserAsync("alice");

        var tokens = await _host.SendAsync(new LoginCommand(userName, password));

        Assert.Null(tokens);
        Assert.Equal(0, await _host.QueryAsync(db => db.RefreshTokens.CountAsync()));
    }

    [Fact]
    public async Task Locks_the_account_after_repeated_failures()
    {
        await _host.CreateUserAsync("alice");

        for (var attempt = 0; attempt < 5; attempt++)
            await _host.SendAsync(new LoginCommand("alice", "wrong-password"));

        var tokens = await _host.SendAsync(new LoginCommand("alice", AuthTestHost.Password));
        Assert.Null(tokens);
    }
}
