# 0012. 1:1 conversations are Direct rooms created by the first message

- **Status:** Accepted
- **Date:** 2026-11-27
- **Related:** [0011](0011-deliver-to-member-user-ids.md), [0013](0013-cross-organization-contacts-via-external-user-grants.md)

## Context
Every contact needs a room to chat in, but creating rooms up front for every pair of users grows as N². Group rooms (named, any number of members, may span organizations via `ChatRoomOrganization`) already existed.

## Decision
- `ChatRoom.Type` is `Group` or `Direct`. A direct message is a two-member `Direct` room — one delivery path and one permission check for both kinds.
- The room is created by the **first message**: `SendDirectMessage(recipientUserId, content)` validates, checks reachability, gets or creates the room, then sends through the normal room path and returns the `chatRoomId`.
- `ChatRoom.DirectKey` (`"{lowerUserId}:{higherUserId}"`) has a unique index, so a pair has at most one direct room even when both send their first message at once; the loser of the race reuses the winner's room. Direct rooms have no name.
- Until then the contact is listed with `roomId: null`.

## Options considered
- **Create on first message** — no empty rooms, no N² growth.
- **Create for every pair up front** — `roomId` always present, but N² rows to create and maintain.
- **Deterministic room id, row created later** — `roomId` always known, but sends to a not-yet-existing room complicate every path.

## Consequences
- The concurrency guarantee relies on the Postgres unique index; the in-memory test provider does not enforce it.
- Invalid first messages are rejected before any room is created.
