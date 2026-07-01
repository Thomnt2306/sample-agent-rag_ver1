## Why

Hệ thống DMS hiện tại (dms-engine) chưa có cơ chế xác thực người dùng — toàn bộ API `/api/*` đều truy cập tự do mà không cần đăng nhập. Khi mở rộng thêm DMS Chatbot và dms-mcp, cần một lớp xác thực tập trung để bảo vệ dữ liệu, kiểm soát phân quyền theo vai trò, và đảm bảo mọi hành động được ghi nhận đúng danh tính người dùng.

## What Changes

- **dms-engine** trở thành Identity Provider (IdP): thêm ASP.NET Core Identity + JWT Bearer, phát hành Access Token (60 phút, HS256) và Refresh Token (7 ngày, lưu DB), cung cấp các endpoint `/api/auth/*`.
- **dms-engine API** được bảo vệ: tất cả `DocumentsController` và các controller hiện có thêm `[Authorize]`; phân quyền theo role (`SystemAdmin`, `DocumentManager`, `Viewer`).
- **dms-engine Razor Pages** hỗ trợ SSO redirect: trang login xử lý thêm query param `redirect_uri` để chatbot có thể redirect người dùng sang đăng nhập và nhận lại JWT.
- **Chatbot (simple-chatbot-python)** thêm JWT middleware: validate JWT do dms-engine phát hành, inject user context vào request; thêm `/auth/callback` endpoint nhận token từ SSO redirect.
- **dms-mcp** thêm token forwarding: mỗi tool call đọc `Authorization` header từ HTTP request context và forward Bearer token sang dms-engine API.
- **Seed data**: tạo tài khoản `admin` / `Admin@123` với role `SystemAdmin` khi bảng Users trống lần đầu.

## Capabilities

### New Capabilities

- `user-management`: Quản lý người dùng trong dms-engine — CRUD user, gán role (`SystemAdmin`, `DocumentManager`, `Viewer`), seed admin mặc định. Bao gồm EF Core Identity schema, migration, và API endpoints `/api/users/*` dành cho `SystemAdmin`.
- `auth-jwt`: Xác thực và phát hành JWT trong dms-engine — đăng nhập, refresh token, logout, lấy thông tin user hiện tại. Endpoints: `POST /api/auth/login`, `POST /api/auth/refresh`, `GET /api/auth/me`, `POST /api/auth/logout`.
- `auth-sso-redirect`: SSO redirect flow giữa chatbot và dms-engine — dms-engine Razor Pages login xử lý `redirect_uri`, chatbot có `/auth/callback` endpoint, frontend lưu JWT vào `httpOnly` cookie.
- `chatbot-jwt-middleware`: JWT validation middleware trong chatbot FastAPI — đọc token từ `Authorization` header hoặc cookie, validate với shared secret, inject user context, trả `401` kèm redirect hint khi token không hợp lệ.
- `mcp-token-forwarding`: Token forwarding trong dms-mcp — mỗi tool handler đọc Bearer token từ MCP HTTP request context, truyền vào `client.py` per-request (không lưu global), dms-engine nhận và validate như bình thường.

### Modified Capabilities

- `dms-mcp`: Tất cả tool calls đến dms-engine phải kèm `Authorization: Bearer {token}` header — thay đổi interface của `client.py` để nhận token parameter.
- `api-controllers`: `DocumentsController` và các controller hiện có thêm `[Authorize]` attribute; một số endpoint phân quyền theo role cụ thể.

## Impact

- **dms-engine**: thêm NuGet packages `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `Microsoft.AspNetCore.Authentication.JwtBearer`; migration mới cho bảng Identity; `Program.cs` cấu hình auth pipeline; `appsettings.json` thêm `Jwt` section (secret, issuer, audience, expiry).
- **simple-chatbot-python**: thêm dependency `PyJWT` (hoặc `python-jose[cryptography]`); thêm middleware module, `/auth/callback` route, frontend JS cập nhật để handle redirect và lưu cookie.
- **dms-mcp**: `client.py` cập nhật để nhận và forward token; tất cả tool handlers trong `tools/` truyền token từ request context.
- **docker-compose.yml**: thêm biến môi trường `JWT_SECRET` dùng chung giữa dms-engine và chatbot.
- **Không breaking** với các MCP client gọi qua stdio (VS Code extension) — fallback service account token từ env var khi không có user Bearer token.
