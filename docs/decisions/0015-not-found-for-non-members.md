# 0015. Non-members get 404, not 403

- **Status:** Accepted
- **Date:** 2026-11-27
- **Related:** [0007](0007-authorization-identity-policy-and-permission-attribute.md)

## Context
Rooms span organizations. Answering "403 Forbidden" for a room id the caller cannot access confirms that the room exists, which leaks information across tenants.

## Decision
Endpoints and hub methods that address a room the caller is not a member of respond as if it does not exist: `404 Not Found` over REST (`GET /api/rooms/{id}/messages`, `POST /api/rooms/{id}/read`) and `"Chat room not found."` over the hub. Membership checks therefore live in the Application layer, not in authorization attributes (which would return 403).

## Options considered
- **404 for non-members** — no existence oracle across organizations.
- **403 for non-members** — more "honest" HTTP semantics, but leaks room existence.

## Consequences
- Clients cannot distinguish "no access" from "no such room" — by design.
