## 1. Database Schema Migration

- [x] 1.1 Cập nhật `db/schema.py`: thêm cột `user_id TEXT NOT NULL DEFAULT 'anonymous'` vào DDL `CREATE_SESSIONS`
- [x] 1.2 Thêm hàm `run_migrations()` trong `db/schema.py` để thực hiện `ALTER TABLE sessions ADD COLUMN user_id` idempotent (try/except OperationalError)
- [x] 1.3 Thêm index `CREATE INDEX IF NOT EXISTS idx_sessions_user ON sessions(user_id)` trong `run_migrations()`
- [x] 1.4 Gọi `run_migrations()` từ `init_db()` sau khi tạo bảng

## 2. Store Layer — User-Scoped CRUD

- [x] 2.1 Cập nhật `create_session()` trong `db/store.py`: thêm param `user_id: str`, insert `user_id` vào row
- [x] 2.2 Cập nhật `list_sessions()`: thêm param `user_id: str`, thêm `WHERE user_id = ?` vào SQL
- [x] 2.3 Cập nhật `get_session()`: thêm param `user_id: str`, thêm `AND user_id = ?` vào SQL (trả `None` nếu không khớp)
- [x] 2.4 Cập nhật `update_session_title()`: thêm param `user_id: str`, thêm `AND user_id = ?` vào câu UPDATE
- [x] 2.5 Cập nhật `delete_session()`: thêm param `user_id: str`, thêm `AND user_id = ?` vào câu DELETE
- [x] 2.6 Cập nhật `touch_session()`: thêm param `user_id: str`, thêm `AND user_id = ?` vào câu UPDATE

## 3. API Layer — Inject User Identity

- [x] 3.1 Cập nhật `api/sessions.py`: inject `Request` và lấy `user_id = request.state.user["sub"]` trong mỗi endpoint
- [x] 3.2 Truyền `user_id` vào `db.create_session()`, `db.list_sessions()`, `db.get_session()`, `db.update_session_title()`, `db.delete_session()`
- [x] 3.3 Cập nhật `api/chat.py`: lấy `user_id` từ `request.state.user["sub"]`, truyền vào `db.get_session()` khi kiểm tra ownership trước khi chat

## 4. Verification

- [x] 4.1 Khởi động server, kiểm tra migration chạy thành công (log không có lỗi)
- [x] 4.2 Đăng nhập với user A, tạo session và gửi tin nhắn — xác nhận session được tạo
- [x] 4.3 Đăng nhập với user B, gọi `GET /api/sessions` — xác nhận không thấy session của user A
- [x] 4.4 User B gọi `GET /api/sessions/{id}` với session_id của user A — xác nhận nhận được 404
- [x] 4.5 User B gọi `POST /api/sessions/{id}/chat` với session_id của user A — xác nhận nhận được 404
