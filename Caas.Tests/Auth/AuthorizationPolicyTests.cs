using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using Caas.Abstractions.Auth;
using Caas.Api.Auth;
using Caas.Infrastructure.Auth;
using Caas.Tests.TestSupport;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Caas.Tests.Auth;

public class AuthorizationPolicyTests : IAsyncLifetime
{
    private readonly CaasApiFactory _factory = new();

    public Task InitializeAsync() => Task.CompletedTask;
    public Task DisposeAsync() => _factory.DisposeAsync().AsTask();

    [Fact]
    public async Task Validly_signed_token_without_an_organization_is_forbidden_on_rest()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenWithoutOrganization());

        var response = await client.GetAsync("/api/conversations");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Validly_signed_token_without_an_organization_cannot_connect_to_the_hub()
    {
        _factory.CreateClient().Dispose();
        await using var connection = _factory.CreateChatConnection(TokenWithoutOrganization());

        await Assert.ThrowsAnyAsync<Exception>(() => connection.StartAsync());
    }

    [Fact]
    public async Task Permission_handler_succeeds_only_with_the_matching_permission_claim()
    {
        var requirement = new RequirePermissionAttribute("external-users:manage");

        Assert.True(await IsGrantedAsync(requirement, new Claim(RequirePermissionAttribute.PermissionClaimType, "external-users:manage")));
        Assert.False(await IsGrantedAsync(requirement, new Claim(RequirePermissionAttribute.PermissionClaimType, "something-else")));
        Assert.False(await IsGrantedAsync(requirement));
    }

    [Fact]
    public void Permission_attribute_carries_itself_as_its_requirement()
    {
        var attribute = new RequirePermissionAttribute("external-users:manage");

        Assert.Same(attribute, Assert.Single(attribute.GetRequirements()));
    }

    private static async Task<bool> IsGrantedAsync(RequirePermissionAttribute requirement, params Claim[] claims)
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "test"));
        var context = new AuthorizationHandlerContext([requirement], user, resource: null);
        await new PermissionHandler().HandleAsync(context);
        return context.HasSucceeded;
    }

    /// <summary>Signed with the real key, so authentication passes; only the identity policy can reject it.</summary>
    private static string TokenWithoutOrganization() => new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
    {
        Issuer = AuthTestHost.Jwt.Issuer,
        Audience = AuthTestHost.Jwt.Audience,
        Expires = DateTime.UtcNow.AddMinutes(5),
        Claims = new Dictionary<string, object>
        {
            [CaasClaimTypes.UserId] = Guid.NewGuid().ToString(),
            [CaasClaimTypes.UserName] = "no-org"
        },
        SigningCredentials = new SigningCredentials(
            JwtAuthenticationSetup.CreateSigningKey(AuthTestHost.Jwt), SecurityAlgorithms.HmacSha256)
    });
}
