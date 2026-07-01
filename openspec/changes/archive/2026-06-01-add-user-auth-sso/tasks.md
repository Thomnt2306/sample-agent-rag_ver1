## 1. dms-engine — Identity & JWT Infrastructure

- [x] 1.1 Thêm NuGet packages: `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `Microsoft.AspNetCore.Authentication.JwtBearer`
- [x] 1.2 Tạo `ApplicationUser : IdentityUser` class và cấu hình `DmsDbContext` kế thừa `IdentityDbContext<ApplicationUser>`
- [x] 1.3 Tạo bảng `RefreshTokens` entity (Id, UserId, Token, ExpiresAt, RevokedAt, CreatedAt) và add vào DbContext
- [x] 1.4 Tạo EF Core migration mới: `AddIdentityAndRefreshTokens` (additive — không drop bảng Documents)
- [x] 1.5 Cấu hình ASP.NET Core Identity services trong `Program.cs` (AddIdentity, AddEntityFrameworkStores)
- [x] 1.6 Thêm `Jwt` section vào `appsettings.json`: `Secret`, `Issuer`, `Audience`, `AccessTokenExpiryMinutes` (60), `RefreshTokenExpiryDays` (7)
- [x] 1.7 Cấu hình JWT Bearer authentication middleware trong `Program.cs` (AddAuthentication, AddJwtBearer với HS256 validation)
- [x] 1.8 Thêm `app.UseAuthentication()` và `app.UseAuthorization()` vào pipeline (trước `MapControllers`)

## 2. dms-engine — Auth Endpoints

- [x] 2.1 Tạo `AuthController` với `POST /api/auth/login`: validate credentials, issue Access Token + Refresh Token, lưu Refresh Token vào DB
- [x] 2.2 Implement `POST /api/auth/refresh`: validate refresh token từ DB, issue new Access Token, trả lỗi 401 nếu expired/revoked
- [x] 2.3 Implement `GET /api/auth/me` với `[Authorize]`: trả về user profile từ JWT claims
- [x] 2.4 Implement `POST /api/auth/logout` với `[Authorize]`: revoke refresh token (set RevokedAt), trả 204
- [x] 2.5 Tạo JWT helper service: đóng gói logic generate/validate Access Token, generate Refresh Token (random 64-byte → base64url)

## 3. dms-engine — User Management Endpoints

- [x] 3.1 Tạo `UsersController` với `[Authorize(Roles = "SystemAdmin")]`
- [x] 3.2 Implement `GET /api/users`: list all users với pagination
- [x] 3.3 Implement `POST /api/users`: create user với email, displayName, password, roles[]
- [x] 3.4 Implement `PUT /api/users/{id}/roles`: update roles
- [x] 3.5 Implement `DELETE /api/users/{id}`: soft delete (set LockoutEnabled + LockoutEnd)

## 4. dms-engine — Seed Data & Protect Existing API

- [x] 4.1 Thêm seed logic trong `Program.cs` startup: tạo admin user (`admin` / `Admin@123`, role `SystemAdmin`) khi `AspNetUsers` trống
- [x] 4.2 Thêm `[Authorize]` attribute lên `DocumentsController` class
- [x] 4.3 Thêm `[AllowAnonymous]` cho `GET /health` endpoint (nếu có)
- [x] 4.4 Verify: tất cả Razor Pages (`/`, `/Index`, `/Search`) hoạt động — xém xét có cần auth không (đề xuất: public cho Phase 1)

## 5. dms-engine — SSO Redirect Support

- [x] 5.1 Thêm `AllowedRedirectOrigins` list vào `appsettings.json` (e.g., `http://chatbot:8020`, `http://localhost:8020`)
- [x] 5.2 Cập nhật Razor Pages `Account/Login.cshtml.cs`: đọc `redirect_uri` query param, validate origin, lưu vào TempData/hidden field
- [x] 5.3 Sau login thành công: nếu `redirect_uri` có và hợp lệ → issue JWT → redirect về `{redirect_uri}?token={jwt}`
- [x] 5.4 Test: truy cập `/Account/Login?redirect_uri=http://localhost:8020/auth/callback` → login → nhận redirect với token

## 6. dms-mcp — Token Forwarding

- [x] 6.1 Cập nhật tất cả functions trong `client.py` thêm parameter `bearer_token: str | None = None`
- [x] 6.2 Trong mỗi function, set header: nếu `bearer_token` → dùng bearer_token, else nếu `DMS_SERVICE_TOKEN` env var → dùng service token, else không set header
- [x] 6.3 Thêm `DMS_SERVICE_TOKEN` vào `config.py` (đọc từ env var, default `None`)
- [x] 6.4 Cập nhật tất cả tool handlers trong `tools/documents.py`, `tools/workflow.py`, `tools/stats.py`: đọc Bearer token từ FastMCP request context và truyền vào client calls
- [x] 6.5 Nghiên cứu FastMCP API để đọc HTTP request header trong tool handler (sử dụng `get_http_request()` hoặc equivalent)
- [x] 6.6 Test: gọi tool qua MCP HTTP với Authorization header → dms-engine nhận đúng token

## 7. chatbot — JWT Middleware

- [x] 7.1 Thêm dependency `PyJWT` vào `requirements.txt`
- [x] 7.2 Thêm config vào `config.py`: `JWT_SECRET`, `JWT_ALGORITHM = "HS256"`, `DMS_ENGINE_URL` (đã có hoặc cần thêm)
- [x] 7.3 Tạo `auth/middleware.py`: FastAPI middleware đọc `dms_token` cookie hoặc `Authorization` header, validate JWT với PyJWT, inject user context vào `request.state`
- [x] 7.4 Register middleware trong `main.py`
- [x] 7.5 Cập nhật tất cả API routes (`/api/sessions/*`, `/api/chat/*`) để phụ thuộc middleware (hoặc dùng FastAPI dependency injection)
- [x] 7.6 Trả `401` với `{"error": "unauthorized", "redirect": "/auth/login"}` khi không có token hoặc token invalid

## 8. chatbot — SSO Callback & Auth Flow

- [x] 8.1 Tạo `auth/router.py` với `GET /auth/callback`: đọc `token` query param, set `httpOnly` cookie `dms_token`, redirect về `/`
- [x] 8.2 Tạo `POST /api/auth/logout`: xóa `dms_token` cookie, optional: gọi dms-engine logout, redirect về login
- [x] 8.3 Register auth router trong `main.py`
- [x] 8.4 Cập nhật `static/app.js` (hoặc thêm `static/auth.js`): kiểm tra JWT expiry từ cookie trên page load; nếu không có hoặc expired → redirect đến `{DMS_ENGINE_URL}/Account/Login?redirect_uri={chatbot_callback_url}`
- [x] 8.5 Thêm logout button/link vào `static/index.html` (gọi `POST /api/auth/logout`)
- [x] 8.6 Cập nhật frontend để pass JWT khi tạo MCP client context (nếu chatbot làm trực tiếp) hoặc để backend tự forward từ cookie

## 9. chatbot — MCP Agent Token Forwarding

- [x] 9.1 Cập nhật `agent/graph.py` hoặc MCP client initialization: truyền `Authorization: Bearer {token}` header khi khởi tạo MCP HTTP client
- [x] 9.2 Đảm bảo token được đọc từ `request.state.token` (được set bởi JWT middleware) — per-request, không global
- [x] 9.3 Test end-to-end: user login → chat request → agent gọi MCP tool → dms-engine nhận đúng user token

## 10. Configuration & Docker

- [x] 10.1 Thêm `JWT_SECRET`, `JWT_ISSUER`, `JWT_AUDIENCE` vào `docker-compose.yml` cho cả dms-engine và chatbot services
- [x] 10.2 Thêm `DMS_SERVICE_TOKEN` vào `docker-compose.yml` cho dms-mcp service
- [x] 10.3 Cập nhật `.env.example` của dms-engine với các JWT config vars
- [ ] 10.4 Cập nhật `README.md` của dms-engine với hướng dẫn cấu hình auth

## 11. Testing & Verification

- [x] 11.1 Test manual: login qua dms-engine `/Account/Login?redirect_uri=...` → nhận JWT → chatbot set cookie
- [x] 11.2 Test: gọi `/api/documents` không có token → 401
- [x] 11.3 Test: gọi `/api/documents` với token → 200
- [x] 11.4 Test: MCP tool call với Bearer → dms-engine nhận đúng user identity
- [x] 11.5 Test: MCP stdio fallback với `DMS_SERVICE_TOKEN`
- [x] 11.6 Test: Refresh token flow (nếu implement proactive refresh trong Phase 1)
