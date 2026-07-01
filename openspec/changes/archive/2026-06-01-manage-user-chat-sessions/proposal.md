## Why

Hiện tại, chatbot lưu các phiên chat trong SQLite nhưng không liên kết với người dùng — toàn bộ người dùng chia sẻ chung một danh sách phiên. Hệ thống đã có xác thực JWT đầy đủ nhưng `user_id` chưa được gắn vào session hay message. Cần cô lập dữ liệu chat theo từng người dùng để đảm bảo bảo mật và trải nghiệm cá nhân hóa.

## What Changes

- Thêm cột `user_id TEXT NOT NULL` vào bảng `sessions` để liên kết phiên chat với người dùng đã đăng nhập.
- Tất cả truy vấn tạo, liệt kê, lấy, cập nhật, xóa session đều được lọc theo `user_id` của người dùng đang đăng nhập (lấy từ `request.state.user["sub"]`).
- API tạo session (`POST /api/sessions`) tự động gán `user_id` từ token JWT, không cần client truyền vào.
- Thêm migration SQLite để tương thích với DB đang chạy (backfill `user_id` bằng giá trị mặc định cho các row cũ).
- Frontend không thay đổi giao diện — chỉ lọc đúng session của người dùng hiện tại.

## Capabilities

### New Capabilities

- `user-scoped-chat-sessions`: Quản lý phiên chat theo từng người dùng — tạo, liệt kê, tải lịch sử chat chỉ hiển thị session thuộc về người dùng đang đăng nhập.

### Modified Capabilities

- `dms-mcp`: Không thay đổi yêu cầu spec.

## Impact

- **DB schema**: Bảng `sessions` thêm cột `user_id`.
- **`db/schema.py`**: Cập nhật DDL và thêm migration.
- **`db/store.py`**: Tất cả hàm CRUD session nhận thêm tham số `user_id`, các câu SQL thêm `WHERE user_id = ?`.
- **`api/sessions.py`**: Trích xuất `user_id` từ `request.state.user["sub"]` và truyền vào store.
- **`api/chat.py`**: Kiểm tra session thuộc về `user_id` hiện tại trước khi xử lý chat.
- **Không ảnh hưởng**: `auth/`, `agent/`, `api/llm_configs.py`, frontend static.
