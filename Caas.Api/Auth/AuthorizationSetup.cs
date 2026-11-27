using Microsoft.AspNetCore.Authorization;

namespace Caas.Api.Auth;

public static class AuthorizationSetup
{
    /// <summary>
    /// Every protected endpoint requires a token that carries a complete CaaS identity (user, name, organization),
    /// so endpoints can read <see cref="ClaimsPrincipalExtensions.GetAuthenticatedUser"/> without checking.
    /// Endpoints opt out with [AllowAnonymous]; finer permissions use <see cref="RequirePermissionAttribute"/>.
    /// </summary>
    public static IServiceCollection AddCaasAuthorization(this IServiceCollection services)
    {
        var requireCaasIdentity = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireAssertion(context => AuthenticatedUser.FromPrincipal(context.User) is not null)
            .Build();

        services.AddAuthorizationBuilder()
            .SetDefaultPolicy(requireCaasIdentity)   // endpoints marked [Authorize], e.g. the chat hub
            .SetFallbackPolicy(requireCaasIdentity); // endpoints with no authorization attribute at all

        services.AddSingleton<IAuthorizationHandler, PermissionHandler>();
        return services;
    }
}
