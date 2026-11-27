# 0002. Clean Architecture layers: Domain, Abstractions, Application, Infrastructure, Api

- **Status:** Accepted
- **Date:** 2026-11-27
- **Related:** [0003](0003-vertical-slices-with-mediatr.md)

## Context
Entities originally lived in Infrastructure, `Caas.Core` was empty, and Infrastructure referenced the feature layer for shared auth types. Features need entities, and Infrastructure must implement the ports features depend on, without either knowing the other.

## Decision
```
Caas.Domain          entities + IAuditable / ISoftDeletable / IArchivable   (no project refs)
Caas.Abstractions    ports & shared contracts: IApplicationDbContext, IAccessTokenGenerator,
                     IChatBroadcaster, IMessagePublisher, JwtOptions, CaasClaimTypes  → Domain
Caas.Application     features (Features/<Feature>/…) as MediatR handlers          → Abstractions
Caas.Infrastructure  EF/Postgres, Identity, JWT, RabbitMQ — implements the ports  → Abstractions only
Caas.Api             transport (controllers, SignalR hub) + composition root      → Application, Infrastructure
```
`Caas.Core` was renamed `Caas.Application` because it is the application/feature layer.

## Options considered
- **Separate Domain + ports in Abstractions** — Application and Infrastructure meet only through Abstractions; no circular references.
- **Entities in Infrastructure** — fine for a data-centric API, but features in another project could not use them without depending on Infrastructure.
- **Repository interface per aggregate** instead of `IApplicationDbContext` — purer, but much more code and loses LINQ composition in handlers.

## Consequences
- Abstractions depends on EF Core (`DbSet<T>` in `IApplicationDbContext`); Domain depends on the Identity model package (`ApplicationUser : IdentityUser<Guid>`). Both are accepted pragmatic leaks.
- Infrastructure must never reference Application; the API project is the only place both are wired together.
