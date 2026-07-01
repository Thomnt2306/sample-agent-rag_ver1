## Why

Hiện tại chatbot chỉ hỗ trợ một cấu hình LLM server duy nhất được khai báo qua biến môi trường, khiến admin phải khởi động lại ứng dụng mỗi khi muốn thử nghiệm với server hoặc model khác. Việc hỗ trợ nhiều cấu hình LLM lưu trong DB và cho phép chuyển đổi active ngay trên giao diện sẽ giúp việc thử nghiệm và vận hành linh hoạt hơn.

## What Changes

- Thêm bảng `llm_configs` vào SQLite DB để lưu các cấu hình LLM (url, api_key, model_name, is_active).
- Thêm REST API CRUD cho `llm_configs`: tạo, đọc, cập nhật, xóa, và chọn active.
- Backend đọc cấu hình LLM từ DB (active config) thay vì từ env vars khi khởi tạo LLM client cho mỗi request chat.
- Env vars vẫn được dùng làm seed config lần đầu nếu chưa có config nào trong DB.
- Giao diện Settings mở rộng: hiển thị danh sách cấu hình LLM, cho phép thêm/sửa/xóa và chọn active.

## Capabilities

### New Capabilities

- `llm-config-management`: Quản lý danh sách cấu hình LLM server trong DB — CRUD cấu hình (url, api_key, model_name), chọn 1 config làm active, backend resolve active config khi gọi LLM.

### Modified Capabilities

*(không có thay đổi requirement ở spec hiện có)*

## Impact

- **DB**: thêm bảng `llm_configs`, migration tương thích.
- **Backend** (`config.py`, `db/schema.py`, `db/store.py`, `api/`, `agent/graph.py`): API mới, đọc LLM config động từ DB.
- **Frontend** (`static/app.js`, `static/index.html`, `static/style.css`): giao diện quản lý configs.
- **Không breaking** với các tính năng sessions/chat hiện có.
