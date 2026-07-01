## Context

Hệ thống DMS gồm ba thành phần chạy độc lập:

- **dms-engine** (ASP.NET Core 9 / port 8080): REST API + Razor Pages, SQLite, không có auth.
- **simple-chatbot-python** (FastAPI / port 8020): LangGraph agent, SSE streaming, kết nối dms-mcp qua MCP HTTP.
- **dms-mcp** (FastMCP / port 8011): MCP server, gọi dms-engine qua `client.py` (httpx) — hiện tại không truyền Authorization header.

Kiến trúc xác thực mức cao đã được xác định trong tài liệu nghiên cứu: dms-engine đóng vai trò IdP duy nhất, phát hành JWT (HS256), chatbot đăng nhập SSO qua redirect flow, dms-mcp forward token per-request.

**Constraints:**
- Phase 1 / demo: không dùng Keycloak hay OAuth2 Authorization Server đầy đủ.
- JWT phải validate được ở cả chatbot (Python) và dms-mcp (Python) chỉ với shared symmetric secret.
- dms-mcp phải tiếp tục hoạt động với MCP stdio transport (VS Code) khi không có user Bearer token.

---

## Goals / Non-Goals

**Goals:**

- dms-engine là IdP duy nhất: quản lý user, role, phát hành JWT.
- Bảo vệ toàn bộ `/api/*` của dms-engine bằng `[Authorize]` (trừ `/api/auth/*` và health check).
- Chatbot đăng nhập qua SSO redirect về dms-engine; lưu JWT trong `httpOnly` cookie.
- dms-mcp forward Bearer token từ MCP HTTP request sang dms-engine API calls (per-request, không global).
- Fallback service account token cho dms-mcp khi không có user token (stdio / test scripts).

**Non-Goals:**

- OAuth2 Authorization Code flow đầy đủ với PKCE.
- Multi-tenant, external IdP (Google, Azure AD).
- Refresh token rotation trong Phase 1 (chỉ cần revoke bằng cách xóa DB entry).
- Rate limiting, brute-force protection trên auth endpoints.
- Frontend chatbot hoàn toàn mới — chỉ thêm auth layer vào static files hiện có.

---

## Decisions

### D1: dms-engine dùng ASP.NET Core Identity + JWT Bearer (không dùng custom auth)

**Rationale:** ASP.NET Core Identity cung cấp sẵn password hashing (PBKDF2), role management, và EF Core integration. Tránh viết tay bảng `Users` với security risks. JWT Bearer middleware validate token mà không cần session store.

**Alternatives considered:**
- Custom `Users` table + BCrypt: phải tự handle password hashing, migration, role claims — reinventing the wheel.
- Session-based auth: không phù hợp microservice (chatbot và dms-mcp cần validate token độc lập).

### D2: JWT algorithm HS256 với shared secret (không dùng RS256)

**Rationale:** Phase 1 — tất cả components đều trong cùng Docker network, share secret qua environment variable. RS256 cần quản lý key pair và public key distribution endpoint, phức tạp không cần thiết cho demo.

**Alternatives considered:**
- RS256: dms-engine public key được expose qua `GET /api/auth/jwks` — chatbot và dms-mcp fetch để validate. Phù hợp production hơn nhưng tốn công setup key pair và cần endpoint thêm.

**Migration path:** Khi chuyển production, thay `SecurityAlgorithms.HmacSha256` → `SecurityAlgorithms.RsaSha256` và add JWKS endpoint. Chatbot/dms-mcp Python side dùng `PyJWT` đều hỗ trợ cả hai.

### D3: SSO flow — Redirect-based (Option B từ research doc), không dùng Embedded Login UI

**Rationale:** dms-engine đã có Razor Pages login. Redirect-based tận dụng lại UI, không cần xây `login.html` mới trong chatbot. Phù hợp hơn cho demo vì tiết kiệm công việc và gần với OAuth2 flow hơn.

**Cơ chế:** dms-engine Razor Pages `Account/Login` xử lý thêm `redirect_uri` query param. Sau login thành công, redirect về `{redirect_uri}?token={jwt}`. Chatbot `/auth/callback` nhận token, set `httpOnly` cookie, redirect về `/`.

**Security note:** Token trong URL query param bị lưu trong browser history. Chấp nhận rủi ro này cho Phase 1 / demo. Production cần Authorization Code exchange (short-lived code → JWT).

### D4: dms-mcp token forwarding — per-request qua function parameter, không dùng context variable

**Rationale:** FastMCP Streamable-HTTP cung cấp access vào raw HTTP request. Tuy nhiên, truyền token qua function parameter (không lưu global/module-level) là cách an toàn nhất — tránh race condition khi nhiều user gọi đồng thời.

**Interface thay đổi của `client.py`:** Tất cả hàm thêm optional parameter `bearer_token: str | None = None`. Nếu `None`, fallback sang `DMS_SERVICE_TOKEN` env var (service account). 

**Alternatives considered:**
- Python `contextvars.ContextVar`: thread-safe nhưng phức tạp hơn và khó test.
- FastMCP dependency injection: chưa stable API, rủi ro khi upgrade FastMCP.

### D5: Chatbot lưu JWT trong `httpOnly` cookie (không dùng localStorage)

**Rationale:** `httpOnly` cookie không accessible từ JavaScript — ngăn XSS steal token. Cookie tự động gửi kèm mọi request đến chatbot backend — tiện hơn localStorage cần manual inject header.

**Alternatives considered:**
- `localStorage`: dễ implement hơn nhưng XSS vulnerability. Chỉ dùng cho dev/demo không phải production.

### D6: Chatbot validate JWT locally bằng PyJWT (không gọi dms-engine /api/auth/me mỗi request)

**Rationale:** Stateless validation — chatbot không cần roundtrip đến dms-engine mỗi request, giảm latency và dependency. Chỉ cần shared `JWT_SECRET`.

**Trade-off:** Revoked tokens vẫn được chatbot chấp nhận cho đến khi hết hạn (60 phút). Chấp nhận cho Phase 1.

---

## Data Model Changes

### dms-engine — ASP.NET Core Identity Tables (new migration)

```
AspNetUsers          — Id (GUID), UserName, Email, PasswordHash, ...
AspNetRoles          — Id, Name (SystemAdmin | DocumentManager | Viewer)
AspNetUserRoles      — UserId, RoleId
RefreshTokens        — Id, UserId, Token (hashed), ExpiresAt, RevokedAt, CreatedAt
```

`RefreshTokens` là bảng custom (không có trong Identity mặc định), lưu server-side để support revoke.

### dms-engine — JWT Claims

```json
{
  "sub": "user-guid",
  "email": "user@example.com", 
  "name": "Display Name",
  "roles": ["DocumentManager"],
  "iat": 1716000000,
  "exp": 1716003600
}
```

---

## Component Interaction Diagram

```
Browser
  │
  ├─ GET http://chatbot:8020/           ─► Chatbot Frontend
  │   No cookie → redirect
  │
  ├─ GET http://dms-engine:8080/Account/Login?redirect_uri=http://chatbot:8020/auth/callback
  │   User enters credentials
  │   dms-engine validates → issues JWT → redirects to:
  │   http://chatbot:8020/auth/callback?token={jwt}
  │
  ├─ GET http://chatbot:8020/auth/callback?token={jwt}
  │   Chatbot backend sets httpOnly cookie dms_token={jwt}
  │   Redirect to /
  │
  └─ POST http://chatbot:8020/api/sessions/{id}/chat  (cookie: dms_token)
      │
      Chatbot middleware validates JWT locally (PyJWT + shared secret)
      Injects user context into request
      │
      LangGraph agent → MCP HTTP call with Authorization: Bearer {jwt}
      │
      dms-mcp tool handler reads Bearer from HTTP request
      Calls client.py with bearer_token parameter
      │
      dms-engine /api/documents  ← Authorization: Bearer {jwt}
      dms-engine validates JWT → processes request
```

---

## Risks / Trade-offs

- **[Risk] Token lộ trong URL** — Redirect-based SSO pass token via query param. → Mitigation: chỉ dùng cho demo/Phase 1; production dùng code exchange pattern.
- **[Risk] Revoked access tokens vẫn valid** — Chatbot validate local, không check revoke list. → Mitigation: access token TTL ngắn (60 phút); đủ cho Phase 1.
- **[Risk] JWT_SECRET bị lộ** — Shared secret trong env var dễ bị expose qua log. → Mitigation: không log env vars; dùng Docker secrets hoặc Vault cho production.
- **[Risk] dms-mcp stdio transport không có user token** — Khi chạy từ VS Code extension, không có Bearer token. → Mitigation: fallback `DMS_SERVICE_TOKEN` env var cho service account scenario.
- **[Risk] Migration breaking existing data** — ASP.NET Core Identity thêm nhiều bảng mới. → Mitigation: migration additive-only, không drop bảng hiện có; test migration với DB có sẵn trước.

---

## Migration Plan

1. **dms-engine:**
   - Add NuGet packages, update `Program.cs` với Identity + JWT Bearer config.
   - Tạo EF Core migration mới (additive — không drop bảng `Documents`).
   - Chạy migration tự động khi startup (đã có pattern này trong `Program.cs`).
   - Seed admin account khi `AspNetUsers` trống.
   - Add `[Authorize]` to `DocumentsController` — breaking đối với unauthenticated callers.

2. **dms-mcp:** Update `client.py` và tất cả tool handlers — backwards compatible vì `bearer_token=None` fallback.

3. **chatbot:** Add JWT middleware, `/auth/callback` endpoint, frontend JS updates.

4. **docker-compose:** Add `JWT_SECRET`, `JWT_ISSUER`, `JWT_AUDIENCE` env vars cho tất cả services.

**Rollback:** Revert `[Authorize]` attribute trên `DocumentsController` và `[AllowAnonymous]` fallback — API trở về trạng thái không có auth.

---

## Open Questions

- **Chatbot login UI**: Có cần custom branding/logo trên trang login dms-engine Razor Pages không? (Hiện tại dùng default Bootstrap layout.)
- **Role-based access trong chatbot UI**: Có cần ẩn/hiện các tính năng theo role của user hay chỉ cần "đã đăng nhập là được"?
- **Refresh token trong chatbot**: Phase 1 implement proactive refresh (< 5 phút trước khi hết hạn) hay chỉ reactive refresh khi nhận 401?
