# 0016. Idempotent development seed with fixed ids

- **Status:** Accepted
- **Date:** 2026-11-27

## Context
Developers and tests need predictable data to log in and chat across organizations without manual setup.

## Decision
In Development, startup applies migrations and runs `DevelopmentDataSeeder`, which inserts only what is missing from `SeedData`:
- Organizations **Acme** (`10000000-…-001`) and **Globex** (`…-002`).
- Users **alice**, **bob** (Acme) and **carol** (Globex) (`20000000-…-001..003`); the shared password comes from `Seed:UserPassword` in `appsettings.Development.json`.
- Group room **"Acme & Globex"** (`30000000-…-001`) with both organizations and all three users.
- **carol** as an external user of Acme.

Anything that already exists — including soft-deleted rows — is left untouched, so manual changes (e.g. revoking carol's grant) survive restarts. The in-process test host reuses the same seeder.

## Options considered
- **Runtime seeder through `UserManager`** — passwords are hashed correctly and the data is reusable from tests.
- **EF `HasData` seeding in migrations** — couples seed data to schema migrations and cannot hash passwords.

## Consequences
- Seed ids are stable and documented in `Caas.Api.http`; tests may rely on them.
- The seed must never run outside Development.
