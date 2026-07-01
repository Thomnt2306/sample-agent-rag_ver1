## Context

Chatbot `src/experiment/simple-chatbot-python` dùng FastAPI + SQLite (aiosqlite, không có ORM). Xác thực đã hoàn thiện qua JWT middleware (`auth/middleware.py`) — mọi request tới `/api/*` đều có `request.state.user["sub"]` chứa user ID.

Vấn đề: bảng `sessions` không có cột `user_id`, nên tất cả người dùng đều thấy và có thể truy cập mọi phiên chat. Cần gắn `user_id` vào session và lọc theo đó.

## Goals / Non-Goals

**Goals:**
- Thêm `user_id TEXT NOT NULL` vào bảng `sessions`.
- Migrate DB hiện có (ALTER TABLE + backfill) mà không mất dữ liệu.
- Tất cả CRUD session (create, list, get, update, delete) lọc theo `user_id` của user đang đăng nhập.
- Chat endpoint kiểm tra session thuộc về user hiện tại trước khi xử lý.

**Non-Goals:**
- Chia sẻ session giữa nhiều user (không trong scope).
- Phân quyền admin xem session của user khác.
- Thay đổi bảng `messages` (không cần — cascade qua `session_id` là đủ).
- Thay đổi giao diện frontend (không cần — lọc ở server là trong suốt với client).

## Decisions

### 1. Nguồn `user_id`
**Quyết định:** Lấy từ `request.state.user["sub"]` (JWT claim) — đã được middleware validate và inject.

**Lý do:** Đây là nguồn tin cậy duy nhất, không cần client truyền vào (tránh spoofing). Tất cả request tới `/api/*` đều có field này nhờ `JwtAuthMiddleware`.

**Phương án thay thế:** Lấy từ header X-User-ID → loại bỏ vì không an toàn, client có thể giả mạo.

---

### 2. Chiến lược migration DB
**Quyết định:** Dùng `ALTER TABLE sessions ADD COLUMN user_id TEXT NOT NULL DEFAULT 'anonymous'` trong hàm `init_db()` (idempotent với try/except), sau đó index trên `user_id`.

**Lý do:** SQLite không hỗ trợ `ALTER TABLE ADD COLUMN NOT NULL` nếu không có DEFAULT. Dùng `'anonymous'` làm sentinel để nhận diện row cũ. Không cần viết migration script riêng — chatbot là dev/prototype, không có production data quan trọng.

**Phương án thay thế:** Xóa và tạo lại bảng → loại bỏ vì mất lịch sử chat đang dùng trong dev.

---

### 3. Truyền `user_id` qua stack
**Quyết định:** Truyền `user_id: str` là parameter tường minh trong từng hàm của `db/store.py`. Không dùng context variable (ContextVar) hay global.

**Lý do:** Đơn giản, dễ test, không có side effect ẩn. FastAPI dependency injection có thể được thêm sau nếu cần, nhưng với codebase nhỏ này explicit param là đủ.

---

### 4. Xử lý session không thuộc về user
**Quyết định:** Trả về `404` (không phân biệt "not found" vs "forbidden") cho mọi trường hợp session không tồn tại hoặc không thuộc về user hiện tại.

**Lý do:** Tránh information leakage — attacker không biết được session có tồn tại hay không. Consistent với behavior hiện tại của endpoint.

## Risks / Trade-offs

| Risk | Mitigation |
|---|---|
| Row cũ có `user_id = 'anonymous'` bị mất khả năng truy cập | Chấp nhận — đây là môi trường dev/prototype. Hoặc có thể để user hiện tại "nhận" session cũ qua script nếu cần. |
| `request.state.user` có thể thiếu `sub` nếu middleware không chạy | Middleware đã enforce `require: ["sub", "exp"]` khi decode JWT — nếu thiếu sẽ bị reject trước khi vào endpoint. |
| Performance: thêm filter `user_id` trên bảng lớn | Thêm index `CREATE INDEX IF NOT EXISTS idx_sessions_user ON sessions(user_id)` — đủ cho scale prototype. |

## Migration Plan

1. Cập nhật `db/schema.py`: thêm `ALTER TABLE` migration chạy khi `init_db()` được gọi lúc startup.
2. Cập nhật `db/store.py`: tất cả session functions nhận thêm `user_id` param.
3. Cập nhật `api/sessions.py`: inject `user_id` từ `request.state.user["sub"]`.
4. Cập nhật `api/chat.py`: truyền `user_id` khi kiểm tra session quyền sở hữu.
5. Restart server — migration tự chạy tại startup.
6. Rollback: khôi phục 4 file trên về trạng thái cũ, xóa cột `user_id` (SQLite không hỗ trợ DROP COLUMN trực tiếp trên phiên bản cũ — nếu cần thì recreate table).

## Open Questions

- Không có open question — scope rõ ràng, tech stack đơn giản.
