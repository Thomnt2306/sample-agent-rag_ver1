## 1. Project Scaffold

- [x] 1.1 Tạo thư mục `src/experiment/simple-chatbot-python/` với cấu trúc: `agent/`, `api/`, `db/`, `static/`
- [x] 1.2 Tạo `requirements.txt` với các dependencies: `fastapi>=0.115.0`, `uvicorn[standard]>=0.30.0`, `langgraph>=0.2.0`, `langchain-openai>=0.2.0`, `langchain-mcp-adapters>=0.1.0`, `aiosqlite>=0.20.0`, `python-dotenv>=1.0.0`, `pydantic>=2.0.0`, `httpx>=0.27.0`
- [x] 1.3 Tạo `config.py` với các biến: `LLM_BASE_URL`, `LLM_API_KEY`, `LLM_MODEL`, `LLM_MAX_TOKENS`, `LLM_TEMPERATURE`, `LLM_HISTORY_LIMIT`, `MCP_SERVER_URL`, `DB_PATH`, `AGENT_MAX_ITERATIONS`, `HOST`, `PORT` — đọc từ env với giá trị mặc định

## 2. Database Layer

- [x] 2.1 Tạo `db/schema.py` — định nghĩa SQL `CREATE TABLE IF NOT EXISTS` cho bảng `sessions` và `messages`, hàm `init_db()` chạy khi startup
- [x] 2.2 Tạo `db/store.py` — hàm async CRUD: `create_session`, `list_sessions`, `get_session`, `update_session_title`, `delete_session`, `add_message`, `get_messages`
- [x] 2.3 Tạo `db/__init__.py`
- [x] 2.4 Verify: chạy `init_db()` độc lập và kiểm tra file SQLite tạo đúng schema

## 3. Session Management API

- [x] 3.1 Tạo `api/sessions.py` — implement 5 endpoints: `POST /api/sessions`, `GET /api/sessions`, `GET /api/sessions/{id}`, `PATCH /api/sessions/{id}`, `DELETE /api/sessions/{id}`
- [x] 3.2 Tạo `api/__init__.py`
- [x] 3.3 Tạo `main.py` — khởi tạo FastAPI app, mount router sessions, cấu hình lifespan, serve static files
- [x] 3.4 Verify: chạy server, test CRUD sessions qua `http://localhost:8020/docs`

## 4. Agent Core

- [x] 4.1 Tạo `agent/state.py` — định nghĩa `AgentState` TypedDict với fields: `messages`, `session_id`, `max_iterations`, `iteration`
- [x] 4.2 Tạo `agent/tools.py` — `load_mcp_tools()` dùng `MultiServerMCPClient` kết nối đến `MCP_SERVER_URL`, cache tools vào module-level variable; `get_tools()` với lazy load fallback
- [x] 4.3 Tạo `agent/graph.py` — định nghĩa LangGraph graph với 2 nodes: `call_llm` (bind tools, invoke LLM) và `call_tools` (ToolNode); edge điều kiện kiểm tra `tool_calls` và `iteration >= max_iterations`
- [x] 4.4 Định nghĩa `SYSTEM_PROMPT` trong `agent/graph.py` mô tả vai trò DMS Assistant và các khả năng
- [x] 4.5 Implement `trim_messages()` trong `agent/graph.py` — giữ system prompt + N messages cuối (dùng `LLM_HISTORY_LIMIT`)
- [x] 4.6 Tạo `agent/__init__.py`
- [x] 4.7 Verify: test agent standalone với câu hỏi mẫu khi `dms-mcp` đang chạy

## 5. SSE Chat Endpoint

- [x] 5.1 Tạo `api/chat.py` — implement `POST /api/sessions/{session_id}/chat` trả về `StreamingResponse` với `media_type="text/event-stream"`
- [x] 5.2 Implement async generator emitting events: `token` (mỗi token LLM), `tool_call` (trước khi gọi tool), `tool_result` (sau khi tool trả về), `done` (kèm `message_id`), `error` (khi có exception)
- [x] 5.3 Persist user message vào SQLite trước khi chạy agent; persist assistant message sau khi stream hoàn tất
- [x] 5.4 Implement auto-title: nếu session title là "New Chat", cập nhật title bằng 50 ký tự đầu của tin nhắn user đầu tiên
- [x] 5.5 Mount router chat trong `main.py`
- [x] 5.6 Verify: test bằng `curl`

## 6. Frontend UI

- [x] 6.1 Tạo `static/index.html` — layout 2 cột: sidebar trái (session list, nút New Chat) và main area phải (chat area, input box)
- [x] 6.2 Tạo `static/style.css` — phân biệt role bằng màu/vị trí (user phải, assistant trái), collapsible tool call styling, typing indicator animation
- [x] 6.3 Tạo `static/app.js` — hàm `loadSessions()`, `selectSession()`, `createSession()`, `deleteSession()`, `sendMessage()`
- [x] 6.4 Implement SSE client trong `app.js`: dùng `EventSource` (hoặc `fetch` với ReadableStream), xử lý từng event type (`token`, `tool_call`, `tool_result`, `done`, `error`)
- [x] 6.5 Implement tool call disclosure trong `app.js`: render collapsed `▶ [tool] name` item; toggle expand/collapse khi click; hiển thị args và result khi mở rộng
- [x] 6.6 Implement settings panel trong `index.html` + `app.js`: form thay đổi `LLM_BASE_URL` và `LLM_MODEL`, lưu vào `localStorage`, gửi kèm mỗi request chat
- [x] 6.7 Implement auto-scroll: sau mỗi token hoặc message mới, scroll chat area xuống cuối
- [x] 6.8 Verify: end-to-end test toàn bộ luồng trong browser với Ollama đang chạy

## 7. Error Handling & Edge Cases

- [x] 7.1 Xử lý trường hợp `dms-mcp` không chạy: trả về `error` SSE event với message rõ ràng, không crash server
- [x] 7.2 Xử lý trường hợp LLM endpoint không available: emit `error` event, log chi tiết
- [x] 7.3 Thêm timeout cho MCP tool calls (mặc định 30s) để tránh hang vô hạn
- [x] 7.4 Validate `session_id` tồn tại trước khi mở SSE stream (trả 404 nếu không tìm thấy)

## 8. Documentation

- [x] 8.1 Viết `README.md` gồm: prerequisites (Python 3.11+, Ollama/LM Studio, dms-mcp), hướng dẫn cài đặt, hướng dẫn chạy, danh sách models được verify hỗ trợ tool calling, cấu hình env vars
