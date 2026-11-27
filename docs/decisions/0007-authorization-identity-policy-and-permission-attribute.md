# 0007. Authorization: identity policy everywhere, permission attribute for role-like checks, data rules in Application

- **Status:** Accepted
- **Date:** 2026-11-27
- **Related:** [0006](0006-jwt-access-tokens-with-rotating-refresh-tokens.md), [0013](0013-cross-organization-contacts-via-external-user-grants.md), [0015](0015-not-found-for-non-members.md)

## Context
Every action repeated `if (AuthenticatedUser.FromPrincipal(User) is not { } user) return Forbid();`, mixing an authorization rule into each action. Future features (organization admins) will need permission checks, and some rules depend on data (room membership, reachability).

## Decision
Three tiers, each in one place:
1. **Identity** — one policy requiring an authenticated user whose token yields a complete `AuthenticatedUser` (`sub`, `name`, `org_id`). It is both the **default** policy (`[Authorize]`, e.g. the chat hub) and the **fallback** policy (endpoints without attributes). Endpoints read the caller with `User.GetAuthenticatedUser()`. Opt out with `[AllowAnonymous]`.
2. **Permissions that depend only on the caller** — `[RequirePermission("...")]`, an `AuthorizeAttribute` that carries its own requirement (`IAuthorizationRequirementData`) checked by one `PermissionHandler` against `permission` claims. Works on controllers and hub methods.
3. **Rules that depend on data** — stay in the Application layer (`ChatAccessRules`), so REST, the hub and the queue consumer share them.

## Options considered
- **Policy-based requirements + handlers** — integrates with ASP.NET Core authorization, hubs, DI and tests.
- **Custom filter attributes (`IAuthorizationFilter`) with logic inside** — bypass the policy system, don't apply to hubs, harder to test. Rejected.
- **Data rules as authorization attributes** — would load data twice, protect HTTP only, and return 403 where we want 404. Rejected.

## Consequences
- No endpoint uses `[RequirePermission]` yet; login must start issuing `permission` claims when admin features arrive.
