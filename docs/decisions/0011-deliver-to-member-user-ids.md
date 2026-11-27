# 0011. Deliver live messages to member user ids, not room groups

- **Status:** Accepted
- **Date:** 2026-11-27
- **Related:** amends [0008](0008-signalr-with-redis-backplane.md); needed by [0012](0012-direct-rooms-created-on-first-message.md)

## Context
Originally each connection joined a SignalR group per room when it connected. A room created afterwards — e.g. a 1:1 room created by someone else's first message — would never reach a recipient who was already online, and membership changes only applied after reconnecting.

## Decision
After storing a message, the consumer loads the room's member ids and broadcasts with `Clients.Users(memberIds)`. A `SubjectUserIdProvider` maps SignalR users to the JWT `sub` claim. Connections no longer join groups.

## Options considered
- **Per-user addressing** — new rooms and membership changes apply immediately; works across instances through the Redis backplane.
- **Room groups + adding other users' connections to new groups** — needs tracking every user's connection ids across instances.

## Consequences
- One extra query per message (member ids of the room).
- Every connection of a member receives every message in that member's rooms; clients filter by `chatRoomId`.
