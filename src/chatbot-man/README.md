# AX Chatbot — chatbot-man

ASP.NET Core 9 web application serving the AX Chatbot frontend and REST API. Implements an Onion Architecture with JWT-based authentication, supporting both direct (local) and SSO login modes.

---

## Architecture

```
AXChatbot.Web           ← MVC views, API controllers, page controllers, Program.cs
AXChatbot.Application   ← Services, DTOs, application-layer interfaces
AXChatbot.Domain        ← Entities, domain interfaces (IRepositories)
AXChatbot.Infrastructure← EF Core DbContext, repository implementations, migrations
```

Auth layer splits controllers into two namespaces:
- `Controllers/Api/`   — JSON REST endpoints (`/api/auth`, `/api/sessions`, `/api/admin/users`, etc.)
- `Controllers/Pages/` — Razor page controllers (`/auth/login`, `/auth/logout`, `/auth/callback`, `/`, `/admin`)

---

## Authentication modes

Set `Auth:Mode` in `appsettings.json`:

| Mode | Behaviour |
|------|-----------|
| `direct` | Validates username/password against local `users` table (BCrypt) |
| `sso` | Redirects unauthenticated users to dms-engine `/Account/Login?redirect_uri=...`; on callback validates the returned JWT with shared secret and issues a local session |

Both modes issue an **HttpOnly `access_token` cookie** (15 min default) plus a refresh-token cookie. The login page JS also stores `refresh_token` in `localStorage` for proactive renewal.

### Default credentials

| Username | Password  | Role  |
|----------|-----------|-------|
| `admin`  | `admin123`| Admin |

Created automatically on first startup via `SeedAdminUserAsync`.

---

## Configuration (`appsettings.json`)

```jsonc
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=db;Database=axchatbot;Username=postgres;Password=..."
  },
  "Jwt": {
    "Key": "<32-char-secret>",
    "Issuer": "AXChatbot",
    "Audience": "AXChatbot"
  },
  "Auth": {
    "Mode": "direct",            // "direct" | "sso"
    "DmsEngineUrl": "http://dms-engine:8080",
    "ChatbotBaseUrl": "http://localhost:8081"
  },
  "ChatbotAgent": {
    "BaseUrl": "http://chatbot-agent:8000"
  }
}
```

---

## Running locally

### Prerequisites

- .NET 9 SDK
- PostgreSQL 15+

### Steps

```bash
# 1. Apply migrations
cd src/chatbot-man
dotnet ef database update --project AXChatbot.Infrastructure --startup-project AXChatbot.Web

# 2. Run
dotnet run --project AXChatbot.Web
```

App listens on `http://localhost:8081` by default (see `Properties/launchSettings.json`).

---

## Running with Docker Compose

```bash
docker compose up chatbot-man
```

The service is defined in `docker-compose.yml` at the repo root. It depends on the `db` (PostgreSQL) service and optionally `dms-engine` for SSO mode.

---

## API surface

| Method | Path | Auth | Description |
|--------|------|------|-------------|
| `POST` | `/api/auth/login` | — | Direct login (username + password) |
| `POST` | `/api/auth/refresh` | cookie | Refresh access token |
| `POST` | `/api/auth/logout` | cookie | Revoke refresh token & clear cookies |
| `GET`  | `/api/sessions` | ✓ | List chat sessions |
| `POST` | `/api/sessions` | ✓ | Create session |
| `GET`  | `/api/sessions/{id}` | ✓ | Get session |
| `PATCH`| `/api/sessions/{id}` | ✓ | Update session title |
| `DELETE`| `/api/sessions/{id}` | ✓ | Delete session |
| `POST` | `/api/sessions/{id}/chat` | ✓ | SSE streaming chat |
| `GET`  | `/api/llm-configs` | Admin | List LLM configs |
| `GET`  | `/api/admin/users` | Admin | List users |
| `POST` | `/api/admin/users` | Admin | Create user |
| `PATCH`| `/api/admin/users/{id}` | Admin | Update user |
| `DELETE`| `/api/admin/users/{id}` | Admin | Delete user |

Page routes:

| Path | Description |
|------|-------------|
| `GET /auth/login` | Login page |
| `GET /auth/logout` | Logout (clears cookies, SSO federated logout) |
| `GET /auth/callback?token=...` | SSO callback — exchanges external JWT for local session |
| `GET /auth/config` | Returns `{mode, sso_available}` (used by login page JS) |
| `GET /auth/sso-url` | Returns `{url}` — the dms-engine SSO redirect URL |
| `GET /` | Chat page (requires auth) |
| `GET /admin` | Admin dashboard (requires Admin role) |

---

## Development tips

- **Migrations**: `dotnet ef migrations add <Name> --project AXChatbot.Infrastructure --startup-project AXChatbot.Web`
- **Logs**: Serilog writes structured JSON to stdout and `/logs/` in the container.
- **Hot reload**: `dotnet watch run --project AXChatbot.Web`
