# 0003. Vertical feature slices with MediatR, pinned to 12.5.0

- **Status:** Accepted
- **Date:** 2026-11-27
- **Related:** [0002](0002-clean-architecture-layering.md)

## Context
Controllers and the hub should stay thin (HTTP/transport concerns only), and each feature's request, handler and rules should be easy to find and test together.

## Decision
Organize the application layer as `Caas.Application/Features/<Feature>/<UseCase>/` with a command/query record and its handler. Transports send them with MediatR's `ISender`. Shared rules for a feature live beside it (e.g. `Features/Chat/ChatAccessRules.cs`).

MediatR is **pinned to 12.5.0**, the last Apache-2.0 release; 13.0+ requires a commercial license key.

## Options considered
- **MediatR 12.5.0** — familiar, free, no license key.
- **MediatR 13+** — maintained, but commercially licensed.
- **No mediator (inject handlers directly)** — fewer dependencies; reconsider if MediatR becomes a burden.

## Consequences
- Upgrading MediatR is a licensing decision, not a routine bump.
- A handler may reuse another use case through `ISender` (e.g. `SendDirectMessage` delegates to `SendChatMessage`) to keep rules in one place.
