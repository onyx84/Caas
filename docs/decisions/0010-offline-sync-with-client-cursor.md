# 0010. Offline sync and history with a client-held cursor and keyset paging

- **Status:** Accepted
- **Date:** 2026-11-27
- **Related:** [0009](0009-persist-then-broadcast-at-least-once.md), [0014](0014-unread-counts-via-read-cursor.md)

## Context
Users who were offline must catch up on messages sent meanwhile, on any device, without the server tracking per-device delivery state.

## Decision
- The client remembers the last message id it saw per room and calls `SyncMessages(roomId, afterMessageId)` after connecting. The same query (`GetRoomMessagesQuery`) backs `GET /api/rooms/{id}/messages?after=&before=&limit=` for history.
- Paging is keyset on `(CreatedAt, Id)` (index `ChatRoomId, CreatedAt`); limit defaults to 50, max 200; results are oldest first. Messages sharing the cursor's timestamp are included rather than risk skipping one. An unknown cursor is ignored (falls back to the newest page).
- Members only; client flow: connect first, then sync, so nothing falls between the two.

## Options considered
- **Client-held cursor** — no per-user server writes, works across devices.
- **Server-tracked delivery state** — enables "delivered" receipts but adds a write per delivery per user.

## Consequences
- Sync may return a message the client already has; de-duplication by id handles it.
- Unread counts are a separate concern ([0014](0014-unread-counts-via-read-cursor.md)).
