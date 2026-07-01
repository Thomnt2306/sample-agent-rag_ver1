## Context

Dự án đã có `dms-mcp` (FastMCP HTTP server, port 8011) expose các tools quản lý tài liệu DMS và `dms-engine` (ASP.NET Core, port 8080) là backend chính. Người dùng nghiệp vụ hiện chưa có cách tương tác tự nhiên với hệ thống. Module chatbot này là một **experiment độc lập** nằm trong `src/experiment/` — không thay đổi các service hiện có, chỉ tiêu thụ API của chúng.

Chatbot cần hỗ trợ hội thoại đa lượt (multi-turn), gọi tools khi cần thiết, và phản hồi streaming để UX mượt mà. Team cũng muốn có bài học thực tiễn về LangGraph, MCP client và local LLM.

## Goals / Non-Goals

**Goals:**
- Web chatbot hoàn chỉnh: backend FastAPI + frontend HTML/JS chạy độc lập.
- LangGraph ReAct agent gọi tools từ `dms-mcp` qua MCP Streamable-HTTP transport.
- SSE streaming — phát tokens và tool events theo thời gian thực.
- Session/history management với SQLite.
- Tương thích OpenAI-compatible API (Ollama, LM Studio).

**Non-Goals:**
- Không thay đổi `dms-engine`, `dms-mcp`, hay `ocr-service`.
- Không authentication/authorization (local experiment).
- Không hỗ trợ upload tài liệu qua chatbot.
- Không Docker Compose integration (trong scope này).
- Không dùng framework frontend phức tạp (React, Vue…).

## Decisions

### D1: LangGraph làm agent framework
**Chọn**: LangGraph (không phải LangChain LCEL hay viết tay state machine).  
**Lý do**: LangGraph đã được dùng trong project, tường minh về luồng (nodes + edges), dễ debug, dễ thêm node mới sau. LCEL thiếu visibility về iteration và tool call loop. State machine tự viết tốn công mà không có lợi thêm ở scope experiment.

### D2: `langchain-mcp-adapters` để load MCP tools
**Chọn**: `MultiServerMCPClient` từ `langchain-mcp-adapters`.  
**Lý do**: Tự động wrap MCP tools thành LangChain `BaseTool` — LangGraph dùng được ngay. Thay thế là gọi MCP SDK trực tiếp và tự wrap, thêm ~100 LOC boilerplate không giá trị học tập.  
**Rủi ro**: Package còn đang phát triển nhanh — pin version trong `requirements.txt`.

### D3: SQLite (aiosqlite) cho session persistence
**Chọn**: SQLite với `aiosqlite`, không dùng ORM.  
**Lý do**: Experiment cục bộ, không cần server DB. `aiosqlite` đủ để async-safe với FastAPI. ORM (SQLAlchemy) thêm complexity không cần thiết. Schema đơn giản (2 bảng: `sessions`, `messages`) — raw SQL rõ ràng hơn.

### D4: SSE (Server-Sent Events) thay vì WebSocket
**Chọn**: SSE (`text/event-stream`).  
**Lý do**: Chat là luồng một chiều server → client. SSE đơn giản hơn WebSocket, native trong browser, không cần thư viện. FastAPI hỗ trợ `StreamingResponse` built-in. WebSocket chỉ cần khi cần full-duplex (không phải trường hợp này).

### D5: Tool loading một lần khi startup
**Chọn**: Load MCP tools một lần khi FastAPI khởi động (lifespan event), lưu vào module-level.  
**Lý do**: Tránh overhead kết nối MCP mỗi request. Nếu `dms-mcp` chưa chạy, fallback là lazy load lần đầu có request và cache lại.

### D6: Message trimming khi lịch sử dài
**Chọn**: Giữ system prompt + N messages gần nhất (configurable, mặc định 20).  
**Lý do**: Local LLM context window thường giới hạn (4K–32K tokens). Toàn bộ lịch sử được lưu SQLite, chỉ cắt khi gửi đến LLM.

## Risks / Trade-offs

| Rủi ro | Mức độ | Giảm thiểu |
|---|---|---|
| Model local không hỗ trợ tool calling | Cao | Document rõ các model được verify: `qwen2.5:7b/14b`, `mistral-nemo:12b`, `llama3.1:8b`. Test trước. |
| `langchain-mcp-adapters` thay đổi API giữa versions | Trung | Pin version chính xác. Nếu không ổn định, fallback dùng `mcp` SDK + tự wrap. |
| Context window overflow với hội thoại dài | Trung | `trim_messages` configurable — giữ system prompt + N messages gần nhất. |
| `dms-mcp` chưa chạy khi chatbot khởi động | Cao (dev) | Lazy load với retry, trả lỗi rõ ràng cho user nếu MCP không available. |
| SSE bị đứt kết nối | Thấp | Frontend dùng `EventSource` — nếu `done` event đã nhận, không retry. |

## Migration Plan

Không có migration — đây là module mới hoàn toàn trong `src/experiment/`. Chạy độc lập:

1. Cài dependencies: `pip install -r requirements.txt`
2. Đảm bảo `dms-mcp` đang chạy trên port 8011
3. Đảm bảo Ollama hoặc LM Studio đang chạy
4. `python main.py` → mở `http://localhost:8020`

Rollback: xóa thư mục `src/experiment/simple-chatbot-python/`.

## Open Questions

- **LM Studio vs Ollama mặc định**: Config hiện mặc định Ollama (`localhost:11434`). Cần confirm môi trường dev team đang dùng gì.
- **Model mặc định**: `qwen2.5:7b` là lựa chọn hiện tại — cần verify model này có sẵn trong môi trường test.
- **Số messages trim mặc định**: 20 messages — có thể cần điều chỉnh tuỳ context window của model.
