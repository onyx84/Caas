# 0008. SignalR with a Redis backplane for real-time chat

- **Status:** Accepted (delivery addressing amended by [0011](0011-deliver-to-member-user-ids.md))
- **Date:** 2026-11-27

## Context
The first transport was a hand-written raw WebSocket endpoint (`/chat`) that could only receive. Clients must receive messages live, reconnect gracefully, and reach users connected to any of several server instances.

## Decision
- Replace the raw WebSocket with a SignalR hub at `/hubs/chat` (`ChatHub`): `SendMessage`, `SendDirectMessage`, `SyncMessages`, `MarkAsRead`; the server calls `MessageReceived` on clients.
- Scale-out uses the SignalR **Redis backplane** (`Microsoft.AspNetCore.SignalR.StackExchangeRedis`, channel prefix `caas`), enabled when `ConnectionStrings:Redis` is set; without it the app runs single-instance (tests, simple dev).
- Browsers cannot set headers on WebSocket/SSE requests, so the hub accepts the JWT from `?access_token=` — configured in the API layer for `/hubs/*` only.

## Options considered
- **SignalR + Redis backplane** — transport fallbacks, reconnects and cross-instance fan-out are solved and battle-tested; Redis was already in the compose stack.
- **Raw WebSockets + per-instance RabbitMQ fan-out** — no Redis, but we would own reconnects, framing and routing.

## Consequences
- Multi-instance routing is only verified with a real Redis; in-process tests run single-instance.
- Access tokens in query strings can appear in server logs; keep request logging of query strings off for `/hubs`.
