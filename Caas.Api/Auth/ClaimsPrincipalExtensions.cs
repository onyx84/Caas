using System.Security.Claims;

namespace Caas.Api.Auth;

public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// The caller's identity. The authorization policy (see <see cref="AuthorizationSetup"/>) guarantees it is present
    /// on every protected endpoint, so a missing identity here is a bug, not a client error.
    /// </summary>
    public static AuthenticatedUser GetAuthenticatedUser(this ClaimsPrincipal principal) =>
        AuthenticatedUser.FromPrincipal(principal)
        ?? throw new InvalidOperationException("No CaaS identity on the caller; is this endpoint marked [AllowAnonymous]?");
}
