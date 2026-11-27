# 0013. Cross-organization contacts via external-user grants

- **Status:** Accepted
- **Date:** 2026-11-27
- **Related:** [0012](0012-direct-rooms-created-on-first-message.md), [0007](0007-authorization-identity-policy-and-permission-attribute.md)

## Context
Users chat 1:1 with people in their organization. People from another organization must be explicitly let in, and removable, without deleting history.

## Decision
- **`OrganizationExternalUser`** (organization, user; soft-deletable) grants a user from another organization access to this organization's people. Grants are **symmetric** and organization-wide.
- **Reachable users** (`ChatAccessRules.ReachableUserIds`): members of your organization, external users granted to it, and — if you are external to other organizations — those organizations' members and externals.
- **Contacts** listed by `GET /api/conversations`: reachable users, plus anyone you already have a direct room with.
- **Revoking a grant** (soft delete) stops new messages both ways and new conversations; existing direct rooms stay listed and readable with `isArchived: true` (computed). Group rooms keep their own model (`ChatRoomOrganization` + membership) and are not governed by grants.
- `isArchived` means read-only to clients; the server also rejects sends to archived rooms or unreachable contacts.
- Grants are managed manually (database/seed) for now.

## Options considered
- **Symmetric org-wide grants** — simple mental model, one row per relationship.
- **One-way grants** — finer control, but confusing asymmetric visibility.
- **Grants also governing group rooms** — would change the existing room model; deferred.

## Consequences
- Endpoints to manage grants (likely `[RequirePermission]`-protected) are a follow-up.
- Re-adding a revoked user means undeleting the grant; the seed never re-adds a revoked grant.
