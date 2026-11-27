# 0001. PostgreSQL with EF Core (Npgsql), run in Docker

- **Status:** Accepted
- **Date:** 2026-11-27

## Context
The initial code referenced the EF Core SQL Server provider while `docker-compose.yml` ran PostgreSQL, so the two disagreed. The SQL Server provider also pulled in a vulnerable transitive package (`System.Security.Cryptography.Pkcs` 9.0.11).

## Decision
Use PostgreSQL, hosted in Docker for development, through EF Core with `Npgsql.EntityFrameworkCore.PostgreSQL`. Schema changes ship as EF migrations in `Caas.Infrastructure/Data/Migrations`, applied automatically at startup in Development only. Credentials come from `.env` (compose) or user-secrets (local runs); `appsettings.json` keeps an empty connection string.

## Options considered
- **PostgreSQL** — matches the compose stack, open source, strong JSON/indexing support.
- **SQL Server** — already referenced, but contradicted the infrastructure and carried the vulnerable dependency.

## Consequences
- `DateTime` values written to `timestamp with time zone` must be UTC; unset columns with non-null `DateTime` need a database default (e.g. `JoinedAt` uses `now()`).
- The in-memory provider used in unit tests does not translate SQL, so new non-trivial queries should be checked against Npgsql translation (`ToQueryString()`), and against a real database once Docker is available.
