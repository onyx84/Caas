# caas-web

A small React + TypeScript chat client for Caas.Api (see ADRs 0017–0019 in `../docs/decisions`).

- **Login page:** sign in with a user name or email and a password.
- **Left panel:** your rooms and contacts with unread badges, most recent first.
- **Right panel:** messages for the selected conversation, a message input and a Send button.
- **Live delivery:** over SignalR (`/hubs/chat`), with catch-up after a reconnect.

## Run it

1. Start the infrastructure from the repo root: `docker compose up -d postgres redis rabbitmq`
2. Run the API (`http://localhost:5074`) with `ConnectionStrings:DefaultConnection` pointing at that Postgres, and optionally `ConnectionStrings:Redis=localhost:6379`. Development already allows this client's origin through `Cors:AllowedOrigins`.
3. Start the client:

   ```sh
   cd caas-web
   npm install
   npm run dev        # http://localhost:5173
   ```

Sign in as a seeded user (`alice`, `bob` or `carol`). The password is `Seed:UserPassword` in `Caas.Api/appsettings.Development.json`. Use two browser tabs to chat as two users; each tab keeps its own session.

To point the client at another API, copy `.env.example` to `.env.local` and set `VITE_API_BASE_URL`.

## Scripts

| Command | What it does |
|---|---|
| `npm run dev` | Dev server on port 5173 (fixed, because the API's CORS list names it) |
| `npm test` | Vitest unit tests (session/refresh, HTTP client, chat state) |
| `npm run build` | Type-check and production build |
| `npm run lint` | ESLint |

## Layout

```
src/api/     types (DTO mirrors), session (tokens + refresh), http, caasApi
src/chat/    chatState (pure reducer), chatConnection (SignalR), useChat (wiring), format
src/pages/   LoginPage, ChatPage
src/components/  ConversationList, MessageList, MessageComposer
```
