## 1. DB Layer

- [x] 1.1 Thêm `CREATE_LLM_CONFIGS` SQL vào `db/schema.py` (bảng `llm_configs` với các cột `id`, `name`, `base_url`, `api_key`, `model_name`, `is_active`, `created_at`, `updated_at`)
- [x] 1.2 Gọi `CREATE TABLE IF NOT EXISTS llm_configs` trong hàm `init_db()` ở `db/schema.py`
- [x] 1.3 Thêm hàm seed `_seed_llm_config_from_env()` trong `db/store.py`: nếu bảng rỗng thì insert 1 config từ env vars với `is_active=1`
- [x] 1.4 Gọi `_seed_llm_config_from_env()` sau `init_db()` trong `main.py`
- [x] 1.5 Thêm CRUD functions vào `db/store.py`: `create_llm_config`, `list_llm_configs`, `get_llm_config`, `update_llm_config`, `delete_llm_config`
- [x] 1.6 Thêm hàm `set_active_llm_config(id)` trong `db/store.py`: dùng transaction để SET `is_active=0` cho tất cả rồi `is_active=1` cho config được chọn
- [x] 1.7 Thêm hàm `get_active_llm_config()` trong `db/store.py`: trả về config có `is_active=1`, hoặc `None` nếu không có

## 2. REST API

- [x] 2.1 Tạo file `api/llm_configs.py` với `APIRouter`, Pydantic models (`LlmConfigCreate`, `LlmConfigUpdate`, `LlmConfigResponse` — mask api_key)
- [x] 2.2 Implement `POST /api/llm-configs` — tạo config mới, trả về 201
- [x] 2.3 Implement `GET /api/llm-configs` — danh sách tất cả configs (api_key masked)
- [x] 2.4 Implement `GET /api/llm-configs/{id}` — chi tiết 1 config (api_key masked), 404 nếu không tồn tại
- [x] 2.5 Implement `PUT /api/llm-configs/{id}` — cập nhật config, 404 nếu không tồn tại
- [x] 2.6 Implement `DELETE /api/llm-configs/{id}` — xóa config; trả về 400 nếu đang active, 404 nếu không tồn tại
- [x] 2.7 Implement `POST /api/llm-configs/{id}/activate` — gọi `set_active_llm_config`, trả về 200 với config vừa activated
- [x] 2.8 Đăng ký router `llm_configs.router` vào FastAPI app trong `main.py` với prefix `/api`

## 3. Backend LLM Resolution

- [x] 3.1 Sửa hàm `_get_llm()` trong `agent/graph.py` thành async (`async def _get_llm()`)
- [x] 3.2 Trong `_get_llm()`, gọi `await db.get_active_llm_config()` để lấy active config
- [x] 3.3 Nếu active config tồn tại, dùng `base_url`, `api_key`, `model_name` từ DB; nếu không, fallback về `config.LLM_BASE_URL`, `config.LLM_API_KEY`, `config.LLM_MODEL`
- [x] 3.4 Cập nhật `call_llm()` trong `agent/graph.py` để `await _get_llm()` (vì giờ là async)

## 4. Frontend — Trang quản lý riêng biệt

- [x] 4.1 Tạo `static/llm-configs.html`: trang standalone với bảng danh sách configs, form thêm/sửa, nút Set Active / Delete
- [x] 4.2 Tạo `static/llm-configs.js`: hàm `loadConfigs()` gọi `GET /api/llm-configs`, render bảng với active badge
- [x] 4.3 Trong `llm-configs.js`: hàm `saveConfig(id?)` — POST khi thêm mới, PUT khi sửa; reload sau khi lưu
- [x] 4.4 Trong `llm-configs.js`: hàm `activateConfig(id)` gọi `POST /api/llm-configs/{id}/activate`, reload
- [x] 4.5 Trong `llm-configs.js`: hàm `deleteConfig(id)` confirm rồi gọi `DELETE /api/llm-configs/{id}`, reload
- [x] 4.6 Thêm CSS cho trang config (table, active badge, form, action buttons) vào `static/style.css`
- [x] 4.7 Xóa logic localStorage `llm_base_url`/`llm_model` khỏi `static/app.js` và cập nhật settings modal trong `index.html` chỉ còn link đến trang config
- [x] 4.8 Xóa per-request LLM override (`llm_base_url`, `llm_model`) khỏi `api/chat.py` và `ChatRequest` model

## 5. Kiểm tra

- [x] 5.1 Chạy app lần đầu, xác nhận DB tự tạo bảng `llm_configs` và seed config từ env vars
- [x] 5.2 Test CRUD API qua Swagger UI (`/docs`): tạo, sửa, xóa, activate config
- [x] 5.3 Kiểm tra chat hoạt động đúng sau khi switch active config (dùng LLM server mới)
- [x] 5.4 Kiểm tra fallback về env vars khi không có active config
- [x] 5.5 Kiểm tra UI Settings hiển thị danh sách, active badge, form Add/Edit hoạt động

