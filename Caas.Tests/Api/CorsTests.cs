using System.Net;
using Caas.Api.Cors;
using Caas.Tests.TestSupport;

namespace Caas.Tests.Api;

public class CorsTests : IAsyncLifetime
{
    private const string AllowedOrigin = "http://localhost:5173";
    private readonly CaasApiFactory _factory = new();
    private HttpClient _client = null!;

    public Task InitializeAsync()
    {
        _client = _factory
            .WithWebHostBuilder(builder => builder.UseSetting($"{CorsSetup.AllowedOriginsKey}:0", AllowedOrigin))
            .CreateClient();
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    [Fact]
    public async Task Preflight_from_an_allowed_origin_is_allowed_with_credentials()
    {
        var response = await _client.SendAsync(Preflight(AllowedOrigin, "/api/auth/login"));

        Assert.Equal(AllowedOrigin, Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.Equal("true", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Credentials")));
    }

    [Fact]
    public async Task Preflight_for_the_chat_hub_is_allowed()
    {
        var response = await _client.SendAsync(Preflight(AllowedOrigin, "/hubs/chat/negotiate"));

        Assert.True(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Preflight_from_an_unknown_origin_is_not_allowed()
    {
        var response = await _client.SendAsync(Preflight("http://evil.test", "/api/auth/login"));

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    private static HttpRequestMessage Preflight(string origin, string path)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, path);
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");
        return request;
    }
}
