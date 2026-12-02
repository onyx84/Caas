# 0017. React + TypeScript web client in `caas-web/`, built with Vite

- **Status:** Accepted
- **Date:** 2026-12-01
- **Related:** [0008](0008-signalr-with-redis-backplane.md), [0009](0009-persist-then-broadcast-at-least-once.md)

## Context
The API had no client, so login, conversations and live delivery could only be exercised through `.http` files and tests. We needed a small browser client to use the chat end to end.

## Decision
- A Vite + React 19 + TypeScript app lives in `caas-web/` at the repo root, next to the .NET projects.
- `src/api/types.ts` mirrors the API DTOs by hand (`AuthTokens`, `ConversationDto`, `ChatMessageDto`, …).
- Live chat uses `@microsoft/signalr` against `/hubs/chat`. It is the only runtime dependency besides React; there is no router, state library or UI kit, and styling is plain CSS.
- Conversation and message state is a pure reducer (`src/chat/chatState.ts`). It de-duplicates messages by `messageId`, as the at-least-once delivery requires.
- A sent message appears when the server echoes it through `MessageReceived`, not optimistically, because sending is asynchronous.
- Vitest covers the client logic (session, http, reducer). The UI is checked by hand.

## Options considered
- **Vite + React + TypeScript**: fast tooling, and the types catch contract drift with the DTOs.
- **Plain JavaScript**: less setup, but nothing checks the API shapes.
- **Console client**: cheaper, but it cannot show the two-panel chat UX.

## Consequences
- The DTO mirrors must be updated by hand when the API contracts change.
- Add a router and state library only when the client outgrows one page and a reducer.
