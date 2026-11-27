# 0006. Short-lived JWT access tokens with rotating, hashed refresh tokens

- **Status:** Accepted
- **Date:** 2026-11-27
- **Related:** [0007](0007-authorization-identity-policy-and-permission-attribute.md)

## Context
Users sign in with user name (or email) and password, then use the resulting identity for both REST and the real-time chat. Tokens must limit the damage if one leaks, be revocable, and carry the organization for multi-tenant rules.

## Decision
- **Access token:** HS256 JWT, 15 minutes, claims `sub` (user id), `name`, `org_id`, `jti`. Validation accepts only HS256 with 30 s clock skew; signing and validation share `JwtAuthenticationSetup`. The app refuses to start without a signing key of at least 32 characters.
- **Refresh token:** 256 random bits, 7 days, stored only as a SHA-256 hash (`RefreshTokens` table), single use: refreshing revokes the old token and records its replacement. Presenting a revoked token is treated as theft and revokes all of the user's refresh tokens.
- **Login:** ASP.NET Identity `UserManager` with lockout (5 failures → 5 minutes); unknown user and wrong password return the same 401.
- Endpoints: `POST /api/auth/login`, `/refresh`, `/logout`, `GET /api/auth/me`.

## Options considered
- **JWT + rotating refresh tokens** — stateless access checks, revocable sessions, works for browser and native clients.
- **Long-lived JWTs only** — simpler, but not revocable.
- **Cookie sessions** — strong for browser-only clients, awkward for SignalR across origins and non-browser clients.

## Consequences
- Logout revokes the refresh token; an issued access token stays valid until it expires (≤ 15 minutes).
- Refresh tokens are returned in the response body; an httpOnly cookie would be safer for browser-only clients if that becomes the main client.
