# 0019. Web client keeps tokens in sessionStorage and refreshes proactively

- **Status:** Accepted
- **Date:** 2026-12-01
- **Related:** [0006](0006-jwt-access-tokens-with-rotating-refresh-tokens.md), [0017](0017-react-web-client-in-caas-web.md)

## Context
Access tokens are short-lived and refresh tokens rotate on every use (ADR 0006). The web client must keep a user signed in across token expiry, and a page reload should not force a new login.

## Decision
- The client stores `AuthTokens` in `sessionStorage`, so they last for the tab and are gone when it closes.
- It calls `POST /api/auth/refresh` about 30 s before `accessTokenExpiresAt`. Concurrent callers share one in-flight refresh, because a rotated refresh token can only be used once.
- An HTTP 401 triggers one refresh and one retry. If the refresh fails, the session is cleared and the login page is shown.
- SignalR gets the current token through `accessTokenFactory`.
- Logout calls `POST /api/auth/logout` and clears storage.

## Options considered
- **sessionStorage + proactive refresh**: survives a reload and uses the existing refresh flow.
- **Memory only**: no persisted tokens, but every reload or expiry means logging in again.
- **httpOnly cookie**: safer against XSS, but needs API changes (cookie issuing, CSRF). Deferred.

## Consequences
- Tokens are readable by scripts on the page, so XSS would expose them. That is accepted for now; revisit with httpOnly cookies before a public deployment.
