## Why

Bản thử nghiệm `simple-chatbot-python` đã xác nhận tính khả thi của kiến trúc LangGraph + MCP nhưng không phù hợp cho production: SQLite không hỗ trợ multi-user, thiếu xác thực/phân quyền, không có admin UI, và không có observability. AX Chatbot là phiên bản production kế thừa toàn bộ logic agent đã được kiểm chứng, đồng thời bổ sung đầy đủ các thành phần vận hành và quản lý cần thiết cho môi trường thực tế.

## What Changes

- **Mới**: Xây dựng `chatbot-man` — thành phần quản lý ASP.NET Core 9 MVC (Onion Architecture) với UI, session management, auth/RBAC, LLM config management, và admin panel
- **Mới**: Xây dựng `chatbot-agent` — FastAPI + LangGraph agent core với SSE streaming, stateless design, kết nối dms-mcp và ocr-mcp qua MCP protocol
- **Mới**: PostgreSQL thay thế SQLite để lưu trữ sessions, messages, users, LLM configs
- **Mới**: Hệ thống xác thực ASP.NET Core Identity + JWT cho chatbot-man
- **Mới**: Observability: Serilog structured logging + OpenTelemetry + Health Checks
- **Mới**: Admin panel để quản lý users, sessions, LLM configurations
- **Mới**: Docker Compose deployment cho toàn bộ production stack
- **Nâng cấp**: LLM configuration management — cho phép cấu hình per-user/per-tenant base URL, model, temperature
- **Nâng cấp**: Chat UI với SSE streaming, tool call disclosure, session history

## Capabilities

### New Capabilities

- `chatbot-agent-core`: FastAPI + LangGraph stateless agent — nhận request từ chatbot-man, chạy ReAct loop với MCP tools, stream SSE events (token, tool_call, tool_result, done, error)
- `chatbot-man-session-management`: CRUD sessions và messages trong PostgreSQL; session lifecycle (create, rename, delete); full message history persistence
- `chatbot-man-auth`: Đăng ký/đăng nhập user, ASP.NET Core Identity, JWT token auth, RBAC (admin/user roles)
- `chatbot-man-llm-config`: Quản lý LLM configurations (base_url, model, temperature, is_default) per-user/per-tenant; CRUD qua admin panel
- `chatbot-man-chat-ui`: Chat UI với Razor Views + Vanilla JS/Alpine.js; SSE streaming; tool call disclosure; session sidebar; settings panel
- `chatbot-man-admin-panel`: Admin UI cho user management, session oversight, LLM config management, system health
- `chatbot-production-infrastructure`: Docker Compose stack cho toàn bộ services (chatbot-man, chatbot-agent, PostgreSQL, dms-mcp, ocr-mcp, dms-engine); Nginx reverse proxy; Health checks

### Modified Capabilities

- `dms-mcp`: Không thay đổi yêu cầu spec — chatbot-agent kết nối đến dms-mcp đang có qua MCP Streamable-HTTP transport, không cần sửa dms-mcp spec

## Impact

- **Mã nguồn mới**: `src/chatbot-man/` (ASP.NET Core 9), `src/chatbot-agent/` (Python FastAPI)
- **Infrastructure**: `docker-compose.yml` cần bổ sung các services mới; PostgreSQL thay thế SQLite
- **Dependencies mới**: Npgsql, EF Core 9, ASP.NET Core Identity, FluentValidation (chatbot-man); FastAPI, LangGraph, langchain-mcp-adapters (chatbot-agent)
- **Ports**: chatbot-man :8081, chatbot-agent :8082 (cần mở trong Docker network)
- **Breaking**: `src/experiment/simple-chatbot-python/` không bị xóa nhưng không còn là production entry point
