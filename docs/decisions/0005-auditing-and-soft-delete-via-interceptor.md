# 0005. Auditing and soft delete via a SaveChanges interceptor and query filters

- **Status:** Accepted
- **Date:** 2026-11-27

## Context
Entities implement `IAuditable` (created/updated timestamps) and `ISoftDeletable` (deleted timestamp). Setting these by hand in every handler is repetitive and easy to forget.

## Decision
`AuditingInterceptor` (a `SaveChangesInterceptor` using `TimeProvider`) stamps `CreatedAt`/`UpdatedAt` and turns `Remove()` of an `ISoftDeletable` entity into an update of `DeletedAt`. Soft-deleted rows are hidden by global query filters on `Organization`, `ChatRoom`, `ChatMessage` and `OrganizationExternalUser`. The EF warning about required navigations to filtered entities is suppressed on purpose: soft-deleted principals intentionally hide their dependents.

## Options considered
- **Interceptor + query filters** — one place, consistent, testable with a fixed clock.
- **Manual stamping in handlers** — explicit, but repetitive and error-prone.

## Consequences
- Code that must see deleted rows (idempotency checks, seeding) uses `IgnoreQueryFilters()` explicitly.
- `CreatedBy`/`UpdatedBy` are not stamped automatically yet; handlers set them where it matters.
