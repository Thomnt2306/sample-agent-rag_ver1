# Giải pháp Xác thực Tập trung cho DMS Engine và DMS Chatbot

**Tổ chức:** Cyber Eye — Beyond Your Eyes  
**Phiên bản:** 1.0  
**Ngày:** Tháng 5, 2026  
**Loại tài liệu:** Đề xuất kỹ thuật — Nghiên cứu giải pháp

---

## 1. Tổng quan vấn đề

Hệ thống DMS hiện tại (**dms-engine**) chưa có cơ chế xác thực người dùng. Tất cả các API đều truy cập được mà không cần đăng nhập. Khi mở rộng thêm **DMS Chatbot** (`simple-chatbot-python`), hệ thống cần:

1. **Xác thực tập trung:** Một nguồn danh tính duy nhất — dms-engine đóng vai trò Identity Provider (IdP) cho toàn bộ hệ sinh thái.
2. **Bảo vệ API dms-engine:** Tất cả các endpoint `/api/*` yêu cầu JWT hợp lệ.
3. **Chatbot đăng nhập qua dms-engine:** Người dùng không tạo tài khoản riêng cho chatbot.
4. **dms-mcp truyền token:** MCP server phải chuyển tiếp JWT từ agent đến dms-engine khi gọi API.

---

## 2. Nguyên tắc thiết kế

- **Single source of truth:** dms-engine là nơi duy nhất quản lý user, role, và phát hành JWT.
- **Stateless token:** Sử dụng JWT (RS256 hoặc HS256) — không cần session server-side; mọi hệ thống chỉ cần validate chữ ký.
- **Phân quyền theo vai trò (RBAC):** Mỗi tài khoản có một hoặc nhiều vai trò; API dms-engine kiểm tra role qua `[Authorize(Roles = "...")]`.
- **Tối giản cho demo:** Không cần triển khai Keycloak hay OAuth2 Authorization Server đầy đủ — tận dụng ASP.NET Core Identity + JWT Bearer.

---

## 3. Kiến trúc xác thực

```
┌──────────────────────────────────────────────────────────────┐
│                  BROWSER / CLIENT                            │
│  Chatbot UI (port 8020)     DMS Web UI (port 8080)          │
│  └─ /login → redirect ──►  POST /api/auth/login             │
│  └─ JWT in localStorage        JWT returned                  │
└───────────────┬───────────────────────────┬──────────────────┘
                │ Bearer {jwt}              │ Bearer {jwt}
┌───────────────▼───────────────┐ ┌─────────▼──────────────────┐
│   CHATBOT BACKEND (port 8020) │ │  DMS ENGINE (port 8080)     │
│   FastAPI / Python            │ │  ASP.NET Core 9             │
│                               │ │                             │
│  ┌──────────────────────────┐ │ │  ┌───────────────────────┐  │
│  │  JWT Middleware           │ │ │  │  ASP.NET Identity     │  │
│  │  Validate JWT with        │ │ │  │  Users, Roles, Claims │  │
│  │  shared secret/public key │ │ │  │                       │  │
│  └──────────────────────────┘ │ │  │  POST /api/auth/login  │  │
│                               │ │  │  POST /api/auth/refresh │ │
│  ┌──────────────────────────┐ │ │  │  GET  /api/auth/me     │  │
│  │  Agent Core (LangGraph)  │ │ │  └───────────────────────┘  │
│  │  pass JWT → MCP calls    │ │ │                             │
│  └──────────────────────────┘ │ │  [Authorize] trên mọi API   │
└───────────────┬───────────────┘ └─────────────────────────────┘
                │ MCP HTTP + Bearer {jwt}
┌───────────────▼────────────────────────────────────────────────┐
│                  DMS-MCP SERVER (port 8011)                    │
│  FastMCP / Python                                              │
│  Nhận JWT từ agent context, forward → dms-engine API calls    │
└────────────────────────────────────────────────────────────────┘
```

---

## 4. Giải pháp cho từng thành phần

### 4.1 dms-engine — Identity Provider + Protected API

**Công nghệ:** ASP.NET Core Identity + `Microsoft.AspNetCore.Authentication.JwtBearer`

**Vai trò (Roles):**

| Role | Mô tả | Quyền tiêu biểu |
|---|---|---|
| `SystemAdmin` | Quản trị hệ thống | Quản lý user, xem toàn bộ log, cấu hình hệ thống |
| `DocumentManager` | Quản lý tài liệu | Upload, review, approve/reject document |
| `Viewer` | Chỉ xem | Đọc document, tìm kiếm |

**Các endpoint xác thực mới:**

| Method | Path | Mô tả | Auth required |
|---|---|---|---|
| `POST` | `/api/auth/login` | Đăng nhập → trả về `access_token` (JWT) + `refresh_token` | Không |
| `POST` | `/api/auth/refresh` | Đổi refresh token → access token mới | Không (cần refresh token hợp lệ) |
| `GET` | `/api/auth/me` | Trả về thông tin user hiện tại + roles | Có |
| `POST` | `/api/auth/logout` | Thu hồi refresh token | Có |

**Cơ chế phát hành JWT:**
- **Access token:** Thời hạn ngắn (mặc định 60 phút), ký bằng symmetric key (HS256) hoặc asymmetric key (RS256).
- **Refresh token:** Thời hạn dài (7 ngày), lưu server-side trong DB để có thể thu hồi (revoke).
- **Claims tiêu chuẩn:** `sub` (userId), `email`, `name`, `roles[]`, `iat`, `exp`.

**Bảo vệ API hiện tại:**

Tất cả controller trong `DocumentsController` và các API mới thêm `[Authorize]`. Phân quyền chi tiết hơn dùng `[Authorize(Roles = "DocumentManager,SystemAdmin")]`.

Endpoint `/health` và trang web (`/`, `/Index`, `/Search`) có thể để public hoặc yêu cầu auth tùy yêu cầu sản phẩm.

**Seed data:** Tạo tài khoản mặc định khi khởi động lần đầu (`admin` / `Admin@123` với role `SystemAdmin`) — chỉ khi bảng Users trống.

---

### 4.2 DMS Chatbot — SSO qua dms-engine

Chatbot không có hệ thống xác thực riêng. Nó sử dụng JWT do dms-engine phát hành. Có hai lựa chọn triển khai:

---

#### Lựa chọn A: Chatbot tự xây trang đăng nhập (Embedded Login UI)

Chatbot có trang `login.html` riêng. Người dùng nhập credential trực tiếp trên chatbot UI, chatbot backend proxy request đến dms-engine để lấy JWT.

**Luồng:**

```
User truy cập http://chatbot:8020
        │
        ▼
Chatbot Frontend kiểm tra localStorage["dms_token"]
        │
   Có token hợp lệ?
   ┌────┴────┐
  Có        Không
   │          │
   ▼          ▼
Vào app   Hiển thị trang /login.html (nằm trong chatbot)
              │
              ▼ User nhập username/password
              │
              ▼ Frontend gọi POST /api/proxy/auth/login
              │    (chatbot backend proxy → dms-engine /api/auth/login)
              │
              ▼ Chatbot backend nhận JWT, trả về browser
              │
              ▼ Lưu JWT vào localStorage, redirect → /
```

Proxy qua chatbot backend giúp tránh CORS khi dms-engine và chatbot ở port/domain khác nhau, đồng thời ẩn URL dms-engine khỏi browser.

---

#### Lựa chọn B: Redirect về trang đăng nhập dms-engine (Redirect-based SSO)

Phương án nhanh hơn — không cần xây trang đăng nhập mới. Chatbot tận dụng trực tiếp trang Razor Pages login sẵn có của dms-engine, tương tự lightweight OAuth2 redirect flow.

**Luồng:**

```
User truy cập http://chatbot:8020
        │
        ▼
Chatbot Frontend: không có JWT hợp lệ
        │
        ▼
Browser redirect ──► http://dms-engine:8080/Account/Login
                     ?redirect_uri=http://chatbot:8020/auth/callback
        │
        ▼
User đăng nhập trên trang login của dms-engine (Razor Pages, đã có sẵn)
        │
        ▼
dms-engine phát hành JWT, redirect về:
http://chatbot:8020/auth/callback?token={jwt}
        │
        ▼
Chatbot /auth/callback endpoint: lưu token vào httpOnly cookie → redirect /
```

**Điều kiện để triển khai:**
- dms-engine Razor Pages login xử lý thêm query param `redirect_uri`.
- Sau đăng nhập thành công, server-side append `?token={jwt}` vào redirect URI và redirect.
- Để hạn chế token lộ trong URL (browser history), nên dùng thêm bước: chatbot backend nhận một `code` ngắn hạn (thay vì JWT trực tiếp) → gọi một internal exchange endpoint để lấy JWT. Đây là cơ chế Authorization Code flow đơn giản hóa, không cần full OAuth2.

**So sánh hai lựa chọn:**

| Tiêu chí | A. Embedded Login UI | B. Redirect-based SSO |
|---|---|---|
| Công việc xây dựng | Xây `login.html` + proxy endpoint trong chatbot | Thêm `redirect_uri` support vào dms-engine Razor Pages |
| UX | Trang đăng nhập nằm trong chatbot | Người dùng thấy trang login dms-engine |
| Tái sử dụng UI | Không | Có — dùng lại Razor Pages |
| Token qua URL | Không | Có (cần xử lý thêm nếu lo ngại) |
| Phù hợp demo | ✓ | ✓ (nhanh hơn nếu dms-engine đã có trang login) |
| Hướng tới production | Cần branding riêng | Gần với OAuth2 OIDC hơn |

**Khuyến nghị:** Lựa chọn **B** nếu dms-engine đã có Razor Pages login — tiết kiệm công xây UI mới. Lựa chọn **A** nếu cần chatbot UI hoàn toàn độc lập hoặc branding riêng.

---

**Chatbot Backend — JWT Validation Middleware (dùng chung cho cả A và B):**

FastAPI middleware (hoặc dependency injection) sẽ:
- Đọc JWT từ `Authorization: Bearer <token>` header hoặc `httpOnly` cookie `dms_token`.
- Validate JWT signature với cùng secret key đã dùng để ký ở dms-engine.
- Inject user info (`user_id`, `roles`, `email`) vào request context.
- Trả `401 Unauthorized` với body `{"redirect": "/login"}` nếu token không hợp lệ hoặc hết hạn — để frontend biết cần redirect thay vì hiển thị lỗi thô.

**Dependency dùng trong FastAPI:** `python-jose[cryptography]` hoặc `PyJWT`.

---

### 4.3 dms-mcp — Token Forwarding

dms-mcp gọi dms-engine thông qua `client.py`. Hiện tại các call không có Authorization header. Cần bổ sung cơ chế truyền token:

**Cơ chế đã chọn: Phương án A — Token qua MCP Header**

Lý do chọn A: dms-engine production không cần tạo service account; token mang danh tính thực của người dùng → audit trail đầy đủ; dễ kiểm soát phân quyền theo role từng người.

```
Chatbot Backend ──► MCP HTTP request ──► dms-mcp ──► dms-engine API
(kèm Authorization:   (header forwarded)              (same Bearer token)
 Bearer {user_jwt})
```

**Cơ chế hoạt động chi tiết:**

1. **Chatbot agent** khởi tạo `MultiServerMCPClient` (langchain-mcp-adapters) với custom header `Authorization: Bearer {user_jwt}` — lấy từ request context của người dùng đang đăng nhập.
2. **dms-mcp FastMCP server** nhận MCP HTTP request. Trong mỗi tool handler, đọc `Authorization` header từ HTTP request context (FastMCP Streamable-HTTP cung cấp access vào raw request).
3. **dms-mcp `client.py`** nhận token qua parameter (không lưu global), đính vào `httpx` request đến dms-engine.
4. **dms-engine** validate JWT như bình thường — không cần biết request đến từ agent hay từ browser.

**Lợi ích so với Service Account:**

| Tiêu chí | A. Token Forwarding (chọn) | B. Service Account |
|---|---|---|
| Audit trail | Theo user thực | Chỉ thấy `mcp-service` |
| Phân quyền | Đúng theo role của user | Cố định theo service account |
| Production-readiness | Không cần account đặc biệt | Phải quản lý thêm credential |
| Độ phức tạp impl | Trung bình | Thấp |
| Phù hợp Phase 1 | ✓ | ✓ |

**Lưu ý triển khai:**
- Token forwarding phải được thực hiện **per-request**, không lưu token vào module-level variable (mỗi user có token khác nhau).
- Nếu dms-mcp được gọi bởi agent không phải chatbot (ví dụ: test script, agent khác), cần có fallback — có thể dùng service account token cho các trường hợp này qua biến môi trường.
- Cần xử lý trường hợp token hết hạn giữa một chuỗi tool call liên tiếp (xem mục 4.4).

---

### 4.4 Xử lý JWT hết hạn — Token Lifecycle Management

Đây là điểm quan trọng để đảm bảo hệ thống không bị lỗi và UX không bị gián đoạn. Có hai loại token với vòng đời khác nhau:

| Token | Thời hạn | Nơi lưu |
|---|---|---|
| Access token | 60 phút | Browser: `httpOnly` cookie hoặc `localStorage` |
| Refresh token | 7 ngày | Browser: `httpOnly` cookie (chỉ gửi đến `/api/proxy/auth/refresh`) |

---

#### Tình huống 1: Access token hết hạn — còn refresh token hợp lệ

Đây là tình huống phổ biến nhất. Xử lý **trong suốt (transparent)** với người dùng.

**Cơ chế Proactive Refresh (chủ động, trước khi hết hạn):**

- Frontend đọc `exp` claim từ JWT mỗi khi load page hoặc trước khi gửi chat request.
- Nếu access token còn < 5 phút hết hạn → tự động gọi `/api/proxy/auth/refresh` để lấy token mới **trước khi** người dùng thực hiện action.
- Người dùng không nhận thấy bất kỳ sự gián đoạn nào.

**Cơ chế Reactive Refresh (phản ứng khi nhận 401):**

```
Client gửi request API → Server trả 401 Unauthorized
        │
        ▼
Fetch interceptor bắt lỗi 401
        │
        ▼
Đang có refresh đang chạy?
   ┌────┴────┐
  Có        Không
   │          │
   ▼          ▼
Queue       Gọi POST /api/proxy/auth/refresh
request     (kèm refresh_token trong cookie)
   │          │
   │     Refresh thành công?
   │     ┌────┴────┐
   │    Có        Không
   │     │          │
   └──►  ▼          ▼
      Lưu token  Xóa toàn bộ token
      mới        Hiển thị toast:
      Retry tất  "Phiên đã hết hạn"
      cả request Redirect /login
      trong queue sau 3 giây
```

**Queue concurrent requests:** Khi nhiều request đồng thời đều nhận 401, chỉ gửi **một lần** refresh request. Tất cả request còn lại được queue và tự động retry sau khi token mới sẵn sàng.

---

#### Tình huống 2: Refresh token hết hạn hoặc bị thu hồi

Người dùng bắt buộc phải đăng nhập lại.

**UX Pattern:**
1. Hiển thị toast notification nhỏ (không phải modal block): *"Phiên làm việc đã hết hạn. Vui lòng đăng nhập lại."*
2. Sau 3 giây, tự động redirect về trang `/login`.
3. Sau khi đăng nhập lại, redirect về trang trước đó nếu có thể (lưu `returnUrl` trong `sessionStorage` trước khi redirect).
4. **Không bao giờ** hiển thị lỗi kỹ thuật thô (`401 Unauthorized`, stack trace...) cho người dùng.

---

#### Tình huống 3: Token hết hạn trong khi SSE streaming (đặc thù chatbot)

Chat endpoint dùng SSE — một HTTP connection dài, có thể kéo dài 30–120 giây khi agent đang chạy tool calls.

**Chiến lược xử lý:**

- **Kiểm tra và refresh trước khi bắt đầu stream:** Chatbot frontend luôn proactive refresh access token (nếu cần) **trước khi** gửi POST đến `/api/sessions/{id}/chat`. Đây là biện pháp chính.
- **Backend validate một lần khi nhận request:** Server chỉ cần validate JWT hợp lệ tại thời điểm nhận request. Toàn bộ agent execution sau đó không cần re-validate — thông thường agent hoàn thành trong < 120 giây, không có nguy cơ token hết hạn giữa chừng nếu đã refresh trước.
- **Cảnh báo sớm từ backend:** Nếu token còn < 3 phút khi nhận request chat, backend có thể gửi SSE event `{"type": "warning", "code": "token_expiring_soon"}` để frontend biết cần refresh ngay sau khi stream kết thúc.
- **Stream bị ngắt giữa chừng (edge case):** Nếu SSE connection bị drop và frontend reconnect với token đã hết hạn → nhận `401` → trigger reactive refresh flow → retry.

---

#### Tóm tắt UX principles

| Tình huống | Hành động hệ thống | Người dùng thấy gì |
|---|---|---|
| Token còn < 5 phút | Proactive refresh tự động | Không có gì |
| Token hết hạn, còn refresh | Reactive refresh + retry | Không có gì (< 1s delay) |
| Refresh token hết hạn | Redirect về login | Toast 3s → trang login |
| Token hết trước khi chat | Refresh → gửi chat | Không có gì |
| Agent đang chạy, token hết | Hoàn thành stream → refresh | Không có gì |

---

## 5. Luồng dữ liệu tổng thể (End-to-End)

```
[Người dùng] ──► [Chatbot Login] ──► [dms-engine /api/auth/login]
                                              │
                                         JWT issued
                                              │
[Browser lưu JWT]  ◄──────────────────────────
        │
        ▼
[Chatbot UI] ──► POST /api/sessions/{id}/chat  (Bearer JWT)
                        │
                        ▼
               [Chatbot Backend]
               Validate JWT ✓
               Start LangGraph agent
                        │
                        ▼
               [Agent] ──► MCP tool call ──► [dms-mcp]
                           (Bearer {user_jwt}    │ Forward user JWT
                            in MCP HTTP header)  ▼
                                        [dms-engine API]
                                        Validate token ✓
                                        Return data
                                                 │
                                                 ▼
                                      [dms-mcp] format response
                                                 │
                                                 ▼
                               [Agent] reasons → [Chatbot Backend]
                                                 │
                                                 ▼
                               SSE stream response ──► [Browser]
```

---

## 6. So sánh phương án xác thực

### 6.1 Tại sao không dùng Keycloak / OAuth2 full?

| Tiêu chí | Shared JWT (đề xuất) | OAuth2 + Keycloak |
|---|---|---|
| Độ phức tạp | Thấp | Cao |
| Phụ thuộc ngoài | Không | Keycloak container |
| Phù hợp demo/POC | ✓ | Overkill |
| Production-ready | Cần nâng cấp | ✓ |
| Thời gian triển khai | 1–2 ngày | 3–5 ngày |

**Kết luận:** Shared JWT là lựa chọn hợp lý cho Phase 1. Khi chuyển sang production (Phase 3+), có thể migrate sang Keycloak bằng cách thay đổi issuer trong config mà không cần refactor logic authorization.

### 6.2 Tại sao không dùng Cookie Session thuần túy?

Kiến trúc microservice (dms-engine ≠ chatbot ≠ dms-mcp) yêu cầu token có thể validate mà không cần gọi về server trung tâm mỗi request. JWT stateless phù hợp hơn.

---

## 7. Bảo mật

| Rủi ro | Biện pháp |
|---|---|
| JWT bị đánh cắp qua XSS | Lưu JWT trong `httpOnly` cookie thay vì `localStorage` trong môi trường production |
| Token không bao giờ hết hạn | Đặt `exp` ngắn (60 phút) + refresh token luân phiên |
| Brute force login | Rate limiting trên endpoint `/api/auth/login` (5 lần/phút/IP) |
| Service account credential lộ | Lưu trong environment variable / Docker secret, không hardcode |
| Privilege escalation | Validate role claim trong mọi endpoint, không chỉ kiểm tra `IsAuthenticated` |
| Refresh token tái sử dụng | Implement refresh token rotation + revocation list trong DB |

---

## 8. Cấu hình môi trường cần bổ sung

**dms-engine (`appsettings.json`):**
```
JWT_SECRET_KEY        — symmetric key để ký JWT (min 32 bytes)
JWT_ISSUER            — vd: "dms-engine"
JWT_AUDIENCE          — vd: "dms-system"
JWT_ACCESS_EXPIRY_MIN — thời hạn access token (phút)
```

**chatbot (`config.py` / `.env`):**
```
DMS_ENGINE_URL        — URL dms-engine (đã có)
JWT_SECRET_KEY        — cùng giá trị với dms-engine
JWT_ISSUER            — cùng giá trị với dms-engine
JWT_AUDIENCE          — cùng giá trị với dms-engine
```

**dms-mcp (`config.py` / `.env`):**
```
DMS_MCP_SERVICE_EMAIL    — email tài khoản service
DMS_MCP_SERVICE_PASSWORD — password tài khoản service
```

---

## 9. Phạm vi công việc cho phase tiếp theo

### dms-engine (ASP.NET Core)

- [ ] Thêm package `Microsoft.AspNetCore.Identity.EntityFrameworkCore` + `Microsoft.AspNetCore.Authentication.JwtBearer`
- [ ] Tạo `AppUser`, `AppRole` entities, cập nhật `DmsDbContext`
- [ ] Tạo migration cho Identity tables
- [ ] Implement `AuthController` với các endpoint login/refresh/me/logout
- [ ] Bảo vệ `DocumentsController` với `[Authorize]`
- [ ] Seed tài khoản admin mặc định khi DB trống
- [ ] Cập nhật `AppConfig` để đọc JWT config từ environment

### Chatbot (Python/FastAPI)

- [ ] Thêm dependency `PyJWT` hoặc `python-jose[cryptography]`
- [ ] Implement `auth.py` — JWT validation FastAPI dependency (đọc từ cookie hoặc header)
- [ ] Thêm endpoint `POST /api/proxy/auth/login` (proxy đến dms-engine, ẩn CORS)
- [ ] Thêm endpoint `POST /api/proxy/auth/refresh` (proxy refresh token)
- [ ] Tạo `login.html` (Lựa chọn A) **hoặc** thêm `redirect_uri` callback endpoint `GET /auth/callback` (Lựa chọn B)
- [ ] Cập nhật middleware để protect `/api/sessions/*` và `/api/chat/*`, trả `{"redirect": "/login"}` khi 401
- [ ] Frontend: fetch interceptor tự động proactive/reactive refresh; toast khi session hết hạn; hiển thị thông tin user
- [ ] Agent: truyền JWT của user vào `MultiServerMCPClient` header khi khởi tạo mỗi request

### dms-mcp (Python/FastMCP)

- [ ] Cập nhật tool handlers để đọc `Authorization` header từ HTTP request context (FastMCP)
- [ ] Cập nhật `client.py` để nhận `token` parameter và đính vào `Authorization: Bearer` header
- [ ] Xử lý `401` từ dms-engine: trả structured error cho agent để agent thông báo người dùng cần đăng nhập lại
- [ ] (Optional fallback) Cấu hình service account token qua env var cho trường hợp gọi ngoài chatbot context

---

## 10. Giai đoạn triển khai đề xuất

```
Phase 1a (Demo auth cơ bản):
  dms-engine: Identity + JWT login API + protect Documents API + seed admin
  Chatbot: Login page (A hoặc B) + JWT validation middleware + proxy auth endpoints
  dms-mcp: Token forwarding qua MCP header

Phase 1b (Hoàn thiện):
  Proactive/reactive token refresh trên frontend
  Refresh token rotation + revocation
  Rate limiting trên login endpoint
  Chatbot hiển thị user info + nút logout
  dms-engine: User management UI cho admin

Phase 2+ (Production-readiness):
  Migrate sang OAuth2/OIDC (Keycloak hoặc .NET Duende IdentityServer)
  Audit log đầy đủ theo user_id trên mọi action
  Token introspection endpoint để các service validate mà không cần shared secret
```

---

*Tài liệu này mô tả giải pháp kiến trúc. Thiết kế chi tiết (data model, code, migration script) sẽ được bổ sung trong phase triển khai.*
