# Decision log

Architecture Decision Records (ADRs) for CaaS: one file per decision, explaining the context, what we chose, what we rejected, and the consequences. Read these before changing something that looks odd — there is usually a reason here.

**Adding one:** use the `record-decision` skill (`/record-decision`), or copy the template in `.claude/skills/record-decision/SKILL.md`. Decisions from approved plans in the `spec-to-implementation` workflow are recorded automatically. Never rewrite an accepted ADR's decision; supersede it with a new one.

| # | Decision | Status | Date |
|---|---|---|---|
| [0001](0001-postgresql-with-ef-core.md) | PostgreSQL with EF Core (Npgsql), run in Docker | Accepted | 2026-11-27 |
| [0002](0002-clean-architecture-layering.md) | Clean Architecture layers: Domain, Abstractions, Application, Infrastructure, Api | Accepted | 2026-11-27 |
| [0003](0003-vertical-slices-with-mediatr.md) | Vertical feature slices with MediatR, pinned to 12.5.0 | Accepted | 2026-11-27 |
| [0004](0004-asynchronous-send-pipeline-over-rabbitmq.md) | Asynchronous send pipeline over RabbitMQ, idempotent by message id | Accepted | 2026-11-27 |
| [0005](0005-auditing-and-soft-delete-via-interceptor.md) | Auditing and soft delete via a SaveChanges interceptor and query filters | Accepted | 2026-11-27 |
| [0006](0006-jwt-access-tokens-with-rotating-refresh-tokens.md) | Short-lived JWT access tokens with rotating, hashed refresh tokens | Accepted | 2026-11-27 |
| [0007](0007-authorization-identity-policy-and-permission-attribute.md) | Authorization: identity policy everywhere, permission attribute for role-like checks, data rules in Application | Accepted | 2026-11-27 |
| [0008](0008-signalr-with-redis-backplane.md) | SignalR with a Redis backplane for real-time chat | Accepted | 2026-11-27 |
| [0009](0009-persist-then-broadcast-at-least-once.md) | Persist, then broadcast; at-least-once delivery with client de-duplication | Accepted | 2026-11-27 |
| [0010](0010-offline-sync-with-client-cursor.md) | Offline sync and history with a client-held cursor and keyset paging | Accepted | 2026-11-27 |
| [0011](0011-deliver-to-member-user-ids.md) | Deliver live messages to member user ids, not room groups | Accepted | 2026-11-27 |
| [0012](0012-direct-rooms-created-on-first-message.md) | 1:1 conversations are Direct rooms created by the first message | Accepted | 2026-11-27 |
| [0013](0013-cross-organization-contacts-via-external-user-grants.md) | Cross-organization contacts via external-user grants | Accepted | 2026-11-27 |
| [0014](0014-unread-counts-via-read-cursor.md) | Unread counts from a per-member read cursor | Accepted | 2026-11-27 |
| [0015](0015-not-found-for-non-members.md) | Non-members get 404, not 403 | Accepted | 2026-11-27 |
| [0016](0016-idempotent-development-seed.md) | Idempotent development seed with fixed ids | Accepted | 2026-11-27 |
| [0017](0017-react-web-client-in-caas-web.md) | React + TypeScript web client in `caas-web/`, built with Vite | Accepted | 2026-12-01 |
| [0018](0018-config-driven-cors-for-browser-clients.md) | Config-driven CORS policy for browser clients | Accepted | 2026-12-01 |
| [0019](0019-web-client-session-in-sessionstorage-with-proactive-refresh.md) | Web client keeps tokens in sessionStorage and refreshes proactively | Accepted | 2026-12-01 |
