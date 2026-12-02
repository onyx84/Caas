# 0018. Config-driven CORS policy for browser clients

- **Status:** Accepted
- **Date:** 2026-12-01
- **Related:** [0017](0017-react-web-client-in-caas-web.md)

## Context
The web client is served from its own origin (Vite on `http://localhost:5173` in dev) and calls the API on another origin (`http://localhost:5074`). The SignalR JS client negotiates with credentials, so a wildcard origin is not allowed.

## Decision
`Caas.Api` registers a named CORS policy from `Cors:AllowedOrigins` (a string array). It allows those exact origins, any header and any method, with `AllowCredentials`. When the list is empty, no CORS middleware is added, so cross-origin calls stay blocked. Development configures `http://localhost:5173`.

## Options considered
- **CORS in the API, driven by config**: the client calls the API the same way in dev and in deployment, and the origins are explicit per environment.
- **Vite dev proxy**: no API change, but only works in dev, and it hides the cross-origin setup a real deployment needs.

## Consequences
- Each deployed client origin must be added to `Cors:AllowedOrigins`.
- The client needs the API base URL (`VITE_API_BASE_URL`).
