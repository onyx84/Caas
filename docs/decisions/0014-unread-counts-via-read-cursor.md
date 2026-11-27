# 0014. Unread counts from a per-member read cursor

- **Status:** Accepted
- **Date:** 2026-11-27
- **Related:** [0010](0010-offline-sync-with-client-cursor.md)

## Context
The conversation list shows an unread count per room. Nothing recorded what a member had read.

## Decision
- `ChatRoomMember.LastReadAt` is a read cursor that only moves forward (`MarkReadUpTo`).
- Clients advance it with the hub method `MarkAsRead(roomId, messageId | null)` or `POST /api/rooms/{id}/read`; a null message marks everything up to now.
- Sending a message marks the room read for the sender.
- **Unread** = messages in the room from other people sent after `LastReadAt` (all of them when it is null).

## Options considered
- **Read cursor per member** — the common industry approach (Slack/Discord-style read state); one row update per read, counts are one indexed query.
- **Per-message read receipts** — enables "seen by" lists, but a row per message per member.

## Consequences
- Unread counts are not pushed live to the user's other devices yet; they refresh when the conversation list is fetched.
