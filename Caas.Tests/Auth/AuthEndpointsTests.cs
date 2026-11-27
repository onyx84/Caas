using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Caas.Application.Features.Auth;
using Caas.Application.Features.Auth.GetCurrentUser;
using Caas.Tests.TestSupport;

namespace Caas.Tests.Auth;

public class AuthEndpointsTests : IAsyncLifetime
{
    private readonly CaasApiFactory _factory = new();
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        _client = _factory.CreateClient();
        await _factory.CreateUserAsync("alice", "Acme");
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    [Fact]
    public async Task Login_then_me_returns_the_user_and_organization()
    {
        var tokens = await LoginAsync();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue(tokens.TokenType, tokens.AccessToken);
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var me = await response.Content.ReadFromJsonAsync<CurrentUserResponse>();
        Assert.Equal("alice", me!.UserName);
        Assert.Equal("Acme", me.OrganizationName);
    }

    [Fact]
    public async Task Login_with_wrong_password_is_unauthorized()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new { userName = "alice", password = "nope" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_without_credentials_is_a_bad_request()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new { userName = "alice" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Me_without_a_token_is_unauthorized()
    {
        var response = await _client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Logout_revokes_the_refresh_token()
    {
        var tokens = await LoginAsync();

        using var logout = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout")
        {
            Content = JsonContent.Create(new { refreshToken = tokens.RefreshToken })
        };
        logout.Headers.Authorization = new AuthenticationHeaderValue(tokens.TokenType, tokens.AccessToken);
        var logoutResponse = await _client.SendAsync(logout);
        var refreshResponse = await _client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = tokens.RefreshToken });

        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, refreshResponse.StatusCode);
    }

    [Fact]
    public async Task Refresh_returns_a_new_token_pair()
    {
        var tokens = await LoginAsync();

        var response = await _client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = tokens.RefreshToken });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var refreshed = await response.Content.ReadFromJsonAsync<AuthTokens>();
        Assert.NotEqual(tokens.RefreshToken, refreshed!.RefreshToken);
    }

    private async Task<AuthTokens> LoginAsync()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new { userName = "alice", password = AuthTestHost.Password });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthTokens>())!;
    }
}
