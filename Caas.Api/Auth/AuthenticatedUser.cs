using System.Security.Claims;
using Caas.Abstractions.Auth;

namespace Caas.Api.Auth;

public sealed record AuthenticatedUser(Guid UserId, string UserName, Guid OrganizationId)
{
    public static AuthenticatedUser? FromPrincipal(ClaimsPrincipal principal) =>
        TryGetGuid(principal, CaasClaimTypes.UserId, out var userId) &&
        TryGetGuid(principal, CaasClaimTypes.OrganizationId, out var organizationId) &&
        principal.FindFirstValue(CaasClaimTypes.UserName) is { Length: > 0 } userName
            ? new AuthenticatedUser(userId, userName, organizationId)
            : null;

    private static bool TryGetGuid(ClaimsPrincipal principal, string claimType, out Guid value) =>
        Guid.TryParse(principal.FindFirstValue(claimType), out value);
}
