## Why

Người dùng hiện tại phải thao tác với DMS thông qua giao diện CRUD truyền thống hoặc REST API — quy trình kỹ thuật, khó tiếp cận với người dùng nghiệp vụ. Xây dựng một chatbot agent cho phép tương tác bằng ngôn ngữ tự nhiên (tiếng Việt và tiếng Anh) giúp thu hẹp khoảng cách đó, đồng thời tạo nền tảng học tập thực tiễn cho team về LLM tool calling, MCP HTTP client, SSE streaming và local LLM integration.

## What Changes

- Thêm module mới `src/experiment/simple-chatbot-python/` — ứng dụng web chatbot hoàn chỉnh (backend + frontend).
- Backend FastAPI cung cấp session management API và SSE streaming chat endpoint.
- Agent core dùng LangGraph (ReAct pattern) — nhận tin nhắn, gọi tools qua `dms-mcp` HTTP server, trả về phản hồi token-by-token.
- SQLite lưu lịch sử hội thoại theo phiên (sessions + messages).
- Frontend đơn giản (HTML + Vanilla JS) với sidebar session list, message area, tool call disclosure, và settings panel.
- Tích hợp với LLM local qua OpenAI-compatible API (Ollama hoặc LM Studio).

## Capabilities

### New Capabilities

- `chatbot-session-management`: Tạo, liệt kê, cập nhật, xóa phiên hội thoại; lưu trữ lịch sử messages theo phiên bằng SQLite.
- `chatbot-agent-core`: LangGraph ReAct agent tải MCP tools từ `dms-mcp`, gọi LLM với tool schema, thực thi tool calls, lặp đến khi có final answer.
- `chatbot-sse-chat`: SSE streaming endpoint nhận tin nhắn người dùng, chạy agent, phát events (`token`, `tool_call`, `tool_result`, `done`, `error`) theo thời gian thực.
- `chatbot-frontend-ui`: Giao diện chat đơn trang — session sidebar, message bubbles, tool call collapsible, streaming indicator, settings panel (thay đổi LLM endpoint/model).

### Modified Capabilities

*(Không có thay đổi yêu cầu ở các spec hiện tại)*

## Impact

- **Mã nguồn mới**: `src/experiment/simple-chatbot-python/` (Python 3.11+)
- **Dependencies mới**: `fastapi`, `uvicorn`, `langgraph`, `langchain-openai`, `langchain-mcp-adapters`, `aiosqlite`, `python-dotenv`, `httpx`, `pydantic`
- **Phụ thuộc runtime**: `dms-mcp` server (port 8011) và một LLM local (Ollama port 11434 hoặc LM Studio port 1234)
- **Không thay đổi**: `dms-engine`, `dms-mcp`, `ocr-service` — chatbot chỉ là consumer
- **Port mới**: 8020 (chatbot backend)
