using Microsoft.AspNetCore.Authorization;

namespace Caas.Api.Auth;

/// <summary>
/// Requires a permission granted to the caller as a <see cref="PermissionClaimType"/> claim. Works on controllers,
/// actions and hub methods. Use it for checks that depend only on who the caller is (e.g. organization admin);
/// checks that depend on data (room membership, reachability) belong in the Application layer's access rules.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequirePermissionAttribute(string permission)
    : AuthorizeAttribute, IAuthorizationRequirement, IAuthorizationRequirementData
{
    public const string PermissionClaimType = "permission";

    public string Permission { get; } = permission;

    public IEnumerable<IAuthorizationRequirement> GetRequirements() => [this];
}

public sealed class PermissionHandler : AuthorizationHandler<RequirePermissionAttribute>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, RequirePermissionAttribute requirement)
    {
        if (context.User.HasClaim(RequirePermissionAttribute.PermissionClaimType, requirement.Permission))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}
