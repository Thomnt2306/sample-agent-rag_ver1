## Context

Chatbot hiện tại đọc cấu hình LLM (base_url, api_key, model, max_tokens, temperature) trực tiếp từ env vars qua `config.py`. Hàm `_get_llm()` trong `agent/graph.py` tạo `ChatOpenAI` mới từ các giá trị đó mỗi lần gọi. Không có cơ chế nào để thay đổi server/model mà không restart process.

Stack: Python, FastAPI, SQLite (aiosqlite), LangGraph, LangChain OpenAI.

## Goals / Non-Goals

**Goals:**
- Lưu nhiều cấu hình LLM trong bảng `llm_configs` của SQLite DB hiện có.
- Cho phép CRUD cấu hình qua REST API.
- Cho phép chọn 1 config làm active — backend dùng active config khi tạo LLM client.
- Giao diện Settings hiển thị và quản lý danh sách configs.
- Env vars seed config đầu tiên nếu DB chưa có config nào.

**Non-Goals:**
- Không validate kết nối LLM khi save config (test-connection là feature riêng).
- Không mã hóa api_key tại rest (SQLite local, bảo mật ở tầng OS/deployment).
- Không hỗ trợ nhiều active config cùng lúc (per-session config).
- Không thay đổi LLM_MAX_TOKENS, LLM_TEMPERATURE qua UI (giữ từ env vars).

## Decisions

### 1. Lưu trong SQLite DB hiện tại (không tạo DB riêng)

Thêm bảng `llm_configs` vào DB hiện có. Không cần deps mới, migration đơn giản qua `init_db()`.

*Phương án loại bỏ: File JSON riêng — phức tạp hơn khi concurrent write, không nhất quán với pattern hiện tại.*

### 2. `is_active` dạng INTEGER (0/1), enforce duy nhất 1 active bằng transaction

Khi SET active một config, dùng transaction: `UPDATE SET is_active=0 WHERE 1`, rồi `UPDATE SET is_active=1 WHERE id=?`. Không dùng UNIQUE constraint vì SQLite không cho phép partial unique cho boolean.

### 3. Backend resolve active config per-request (không cache tại startup)

`_get_llm()` trong `agent/graph.py` gọi async DB lookup để lấy active config mỗi request. Đảm bảo thay đổi active có hiệu lực ngay lập tức không cần restart.

*Trade-off: thêm 1 DB query mỗi LLM call. Chấp nhận được vì SQLite local, latency < 1ms.*

### 4. Fallback về env vars nếu không có active config

Nếu DB chưa có config hoặc không có config nào `is_active=1`, `_get_llm()` dùng giá trị từ `config.py`. Đảm bảo backward compatibility.

### 5. API endpoint: `/api/llm-configs`

REST CRUD chuẩn, nhất quán với `/api/sessions`. Router mới `api/llm_configs.py`. `api_key` trả về masked (hiển thị `****` trừ 4 ký tự cuối) trong list/get response để tránh leak qua UI.

### 6. UI: trang quản lý riêng biệt (`llm-configs.html`)

Tạo trang standalone `static/llm-configs.html` + `static/llm-configs.js` cho việc quản lý configs — hoàn toàn tách khỏi `index.html`/`app.js` vốn chỉ tập trung vào chatbot. Settings modal trong `index.html` chỉ giữ lại button "Quản lý LLM Servers" dẫn đến trang mới, và bỏ phần override localStorage vì backend đã dùng active config từ DB.

*Lý do:* Config management là admin task, không phải core chat flow. Tách ra giúp `app.js` gọn hơn, trang config có thể bookmark và truy cập độc lập.

## Risks / Trade-offs

- **[Risk] api_key lưu plaintext trong SQLite** → Mitigation: chấp nhận cho môi trường local/development; document rõ trong README. Không expose DB file.
- **[Risk] Race condition khi 2 client cùng switch active** → Mitigation: aiosqlite serialize writes theo asyncio event loop; SQLite file lock xử lý concurrent access.
- **[Risk] DB migration khi upgrade** → Mitigation: `CREATE TABLE IF NOT EXISTS` trong `init_db()` — idempotent, không breaking với DB hiện có (sessions/messages không bị ảnh hưởng).
