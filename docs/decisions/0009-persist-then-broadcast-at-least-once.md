# 0009. Persist, then broadcast; at-least-once delivery with client de-duplication

- **Status:** Accepted
- **Date:** 2026-11-27
- **Related:** [0004](0004-asynchronous-send-pipeline-over-rabbitmq.md), [0010](0010-offline-sync-with-client-cursor.md)

## Context
A message shown live but never stored would later "disappear" from history and sync, and live delivery must not be lost if a server crashes between storing and broadcasting.

## Decision
- The queue consumer (`PersistChatMessageHandler`) stores the message first, then broadcasts it. A rejected message (sender may no longer post) is neither stored nor broadcast.
- On redelivery the insert is skipped but the message is **broadcast again**, so a crash between save and broadcast cannot lose the live update.
- Sending re-checks access synchronously (`SendChatMessage`) so the sender gets an immediate reason; the consumer re-checks as a second line of defense.
- Clients **de-duplicate by `messageId`**: duplicates can arrive from redelivery and from overlapping sync and live delivery.

## Options considered
- **Persist then broadcast** — what users see always matches history; a few milliseconds of latency.
- **Broadcast immediately, persist later** — lowest latency, but users may see messages that are later rejected or lost.

## Consequences
- Every client must implement id-based de-duplication; this is part of the client contract.
