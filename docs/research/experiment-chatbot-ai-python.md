# Đề xuất kỹ thuật: DMS Chatbot Agent (Python)

**Tổ chức:** Cyber Eye — Beyond Your Eyes  
**Phiên bản:** 1.0  
**Ngày:** Tháng 5, 2026  
**Loại tài liệu:** Đề xuất kỹ thuật — Thử nghiệm (Experiment)  
**Vị trí mã nguồn dự kiến:** `src/experiment/simple-chatbot-python/`

---

## 1. Mục tiêu

Xây dựng một **web chatbot application** cho phép người dùng tương tác với hệ thống DMS thông qua ngôn ngữ tự nhiên tiếng Việt (và tiếng Anh). Chatbot đóng vai trò là **AI Agent trung gian** — nhận yêu cầu từ người dùng, suy luận bằng LLM, rồi gọi công cụ qua `dms-mcp` HTTP server để thực hiện hành động.

### 1.1 Bài toán cụ thể

Người dùng hiện tại phải thao tác với DMS qua giao diện CRUD truyền thống hoặc REST API. Chatbot giúp họ dùng câu hỏi tự nhiên như:

- *"Hiện có bao nhiêu tài liệu cần review?"*
- *"Tìm các nghị quyết từ tháng 4 năm 2026"*
- *"Duyệt tài liệu DOC-0042, chất lượng đọc tốt rồi"*
- *"Từ chối tài liệu DOC-0031 vì ảnh scan quá mờ"*

Thay vì viết API call thủ công, agent tự dịch ý định người dùng thành chuỗi tool calls thích hợp.

### 1.2 Giá trị học tập

Đây là experiment giúp team nắm vững:

1. **LLM tool calling** — cách LLM quyết định khi nào và tool nào để gọi.
2. **MCP HTTP client** — kết nối đến MCP server qua HTTP từ một ứng dụng Python bên ngoài.
3. **Streaming response** — trả về câu trả lời token-by-token qua SSE để UX mượt mà.
4. **Session & history management** — lưu lịch sử hội thoại, cho phép LLM có ngữ cảnh đa lượt.
5. **Local LLM integration** — kết nối với Ollama hoặc LM Studio qua OpenAI-compatible API.

---

## 2. Kiến trúc tổng thể

```
┌─────────────────────────────────────────────────────────────┐
│                    BROWSER (Client)                         │
│   Chat UI — HTML + Vanilla JS                               │
│   WebSocket / SSE streaming                                 │
└───────────────────────────┬─────────────────────────────────┘
                            │  HTTP (REST + SSE)
┌───────────────────────────▼─────────────────────────────────┐
│              CHATBOT BACKEND  (FastAPI, Python)             │
│                                                             │
│  ┌─────────────────┐   ┌──────────────────────────────┐    │
│  │  Session API    │   │        Agent Core            │    │
│  │  POST /sessions │   │   LangGraph ReAct Graph      │    │
│  │  GET  /sessions │   │   - State: messages + ctx    │    │
│  │  GET  /sessions │   │   - Nodes: call_llm,         │    │
│  │       /{id}/    │   │           call_tools,        │    │
│  │       messages  │   │           stream_response    │    │
│  │  DELETE /...    │   └─────────────┬────────────────┘    │
│  └────────┬────────┘                 │                      │
│           │                         │  LLM API calls        │
│  ┌────────▼────────┐   ┌────────────▼──────────────────┐   │
│  │  SQLite Store   │   │  OpenAI-compatible LLM Client  │   │
│  │  sessions       │   │  (langchain-openai)            │   │
│  │  messages       │   │  base_url: Ollama / LM Studio  │   │
│  └─────────────────┘   └────────────┬──────────────────┘   │
└────────────────────────────────────-│──────────────────────-┘
                                      │  MCP Streamable-HTTP
┌─────────────────────────────────────▼────────────────────────┐
│              dms-mcp SERVER  (FastMCP, port 8011)            │
│   Tools: list_pending_documents, get_document_for_review,    │
│           update_document_text, approve_document, ...        │
│   Resources: dms://queue/needs_review, dms://statistics      │
└─────────────────────────────────────┬────────────────────────┘
                                      │  HTTP REST
┌─────────────────────────────────────▼────────────────────────┐
│              DMS ENGINE  (ASP.NET Core, port 8080)           │
└──────────────────────────────────────────────────────────────┘
```

### 2.1 Luồng xử lý một tin nhắn

```
User gõ tin nhắn
        │
        ▼
POST /sessions/{id}/chat  (FastAPI)
        │
        ▼
Tải lịch sử hội thoại từ SQLite
        │
        ▼
Khởi chạy LangGraph Agent Graph
        │ ┌──────────────────────────────────┐
        │ │  Node: call_llm                  │
        │ │  - Gửi messages + tools schema   │
        │ │    đến LLM (Ollama/LM Studio)    │
        │ │  - Nhận tool_calls hoặc text     │
        │ └──────────┬───────────────────────┘
        │            │ tool_calls?
        │ ┌──────────▼───────────────────────┐
        │ │  Node: call_tools                │
        │ │  - Gọi dms-mcp qua MCP HTTP      │
        │ │  - Nhận observations             │
        │ └──────────┬───────────────────────┘
        │            │ (loop → call_llm)
        │ ┌──────────▼───────────────────────┐
        │ │  Node: stream_response           │
        │ │  - Stream token qua SSE          │
        │ └──────────────────────────────────┘
        │
        ▼
Lưu assistant message vào SQLite
        │
        ▼
Client nhận response stream
```

---

## 3. Tech Stack

| Thành phần | Công nghệ | Phiên bản tối thiểu | Lý do chọn |
|---|---|---|---|
| Backend web framework | FastAPI | 0.115+ | Async-native, SSE support, OpenAPI tự sinh |
| ASGI server | Uvicorn | 0.30+ | Production-ready, hỗ trợ liveliness |
| Agent framework | LangGraph | 0.2+ | Nhất quán với dự án, tường minh, dễ debug |
| LLM client | langchain-openai | 0.2+ | OpenAI-compatible → hoạt động với Ollama và LM Studio |
| MCP client | langchain-mcp-adapters | 0.1+ | Bọc MCP tools thành LangChain tools — tích hợp tự nhiên với LangGraph |
| Database | SQLite (aiosqlite) | — | Nhẹ, không cần server, phù hợp experiment |
| Frontend | Vanilla HTML + JS | — | Không cần build step, dễ mở rộng |
| Python | 3.11+ | — | Nhất quán với project |

### 3.1 LLM — Ollama vs LM Studio

Cả hai đều expose OpenAI-compatible API. Chỉ cần thay đổi `base_url` trong config:

| Provider | Default URL | Lưu ý |
|---|---|---|
| Ollama | `http://localhost:11434/v1` | Cần set `OLLAMA_ORIGINS=*` để allow CORS nếu gọi từ browser |
| LM Studio | `http://localhost:1234/v1` | Bật "Local Server" trong Settings |

**Model khuyến nghị cho tool calling:**
- `qwen2.5:7b` hoặc `qwen2.5:14b` — hỗ trợ tool calling tốt, tiếng Việt ổn
- `mistral-nemo:12b` — tool calling mạnh, ngữ cảnh dài
- `llama3.1:8b` — baseline tốt cho tool calling

> **Lưu ý quan trọng:** Không phải mọi model đều hỗ trợ tool calling (function calling). Phải chọn model có hỗ trợ. Kiểm tra bằng Ollama: `ollama show qwen2.5 --modelfile` và xác nhận có `PARAMETER stop` với định dạng tool call.

---

## 4. Mô hình dữ liệu (SQLite)

```sql
-- Phiên chat
CREATE TABLE sessions (
    id          TEXT PRIMARY KEY,          -- UUID v4
    title       TEXT NOT NULL,             -- Tóm tắt ngắn của tin nhắn đầu (tự sinh)
    created_at  TEXT NOT NULL,             -- ISO-8601 UTC
    updated_at  TEXT NOT NULL              -- Cập nhật mỗi khi có tin nhắn mới
);

-- Tin nhắn trong phiên
CREATE TABLE messages (
    id          TEXT PRIMARY KEY,          -- UUID v4
    session_id  TEXT NOT NULL REFERENCES sessions(id) ON DELETE CASCADE,
    role        TEXT NOT NULL CHECK(role IN ('user','assistant','tool')),
    content     TEXT NOT NULL,             -- Nội dung tin nhắn (plain text hoặc JSON)
    tool_calls  TEXT,                      -- JSON array nếu assistant gọi tools
    tool_name   TEXT,                      -- Tên tool nếu role='tool'
    created_at  TEXT NOT NULL
);

CREATE INDEX idx_messages_session ON messages(session_id, created_at);
```

**Lưu ý thiết kế:**

- `tool_calls` và `tool_name` lưu JSON string — đủ cho mục đích hiển thị lịch sử.
- Toàn bộ lịch sử một phiên được nạp vào memory khi gửi request đến LLM — phù hợp với phiên ngắn (< 50 messages). Nếu phiên dài hơn, có thể cắt bớt `messages` để không vượt context window.
- `updated_at` trong `sessions` dùng để sort danh sách phiên theo "gần nhất".

---

## 5. Cấu trúc thư mục dự kiến

```
src/experiment/simple-chatbot-python/
├── main.py                  # FastAPI app entry point
├── config.py                # LLM_BASE_URL, LLM_MODEL, MCP_SERVER_URL, DB_PATH
├── requirements.txt
├── README.md
│
├── agent/
│   ├── __init__.py
│   ├── graph.py             # LangGraph graph definition (nodes + edges)
│   ├── state.py             # AgentState TypedDict
│   └── tools.py             # MCP tool loader (langchain-mcp-adapters)
│
├── api/
│   ├── __init__.py
│   ├── sessions.py          # CRUD endpoints cho sessions
│   └── chat.py              # SSE streaming chat endpoint
│
├── db/
│   ├── __init__.py
│   ├── schema.py            # CREATE TABLE statements + migration
│   └── store.py             # async CRUD functions (aiosqlite)
│
└── static/
    ├── index.html           # Single-page chat UI
    ├── app.js               # SSE client, session management
    └── style.css
```

---

## 6. Thiết kế Agent (LangGraph)

### 6.1 State Schema

```python
from __future__ import annotations
from typing import Annotated
from typing_extensions import TypedDict
from langchain_core.messages import BaseMessage
from langgraph.graph.message import add_messages

class AgentState(TypedDict):
    messages: Annotated[list[BaseMessage], add_messages]
    session_id: str
    max_iterations: int      # Hard cap — mặc định 10
    iteration: int           # Bộ đếm để tránh vòng lặp vô hạn
```

### 6.2 Graph Nodes

```
                 ┌─────────────┐
    START ──────►│  call_llm   │
                 └──────┬──────┘
                        │
              ┌─────────▼──────────┐
              │  tool_calls exist?  │
              └──┬──────────────┬──┘
                 │ YES          │ NO
          ┌──────▼──────┐  ┌───▼────┐
          │ call_tools  │  │  END   │
          └──────┬──────┘  └────────┘
                 │
          ┌──────▼──────┐
          │ max reached?│
          └──┬──────┬───┘
             │YES   │ NO
          ┌──▼──┐   └──► call_llm (loop)
          │ END │
          └─────┘
```

**Node `call_llm`:**

```python
async def call_llm(state: AgentState) -> AgentState:
    llm_with_tools = llm.bind_tools(mcp_tools)
    response = await llm_with_tools.ainvoke(state["messages"])
    return {"messages": [response], "iteration": state["iteration"] + 1}
```

**Node `call_tools`:**

```python
async def call_tools(state: AgentState) -> AgentState:
    tool_node = ToolNode(mcp_tools)
    result = await tool_node.ainvoke(state)
    return result
```

### 6.3 MCP Tool Loading

Sử dụng `langchain-mcp-adapters` để load tools từ dms-mcp HTTP server:

```python
from langchain_mcp_adapters.client import MultiServerMCPClient

async def load_mcp_tools():
    client = MultiServerMCPClient({
        "dms": {
            "url": "http://127.0.0.1:8011/mcp",
            "transport": "streamable_http",
        }
    })
    tools = await client.get_tools()
    return tools
```

Tools được nạp một lần khi khởi động server, lưu vào biến module-level. Không nạp lại theo từng request để tránh overhead.

### 6.4 System Prompt

Agent nhận system prompt cố định mô tả vai trò và các tool có sẵn. Có thể kết hợp với `review_assistant_system` prompt từ dms-mcp:

```python
SYSTEM_PROMPT = """Bạn là DMS Assistant — trợ lý quản lý tài liệu thông minh của Cyber Eye.
Bạn giúp người dùng tương tác với hệ thống DMS thông qua ngôn ngữ tự nhiên.

Các khả năng của bạn:
- Xem danh sách tài liệu theo trạng thái, loại tài liệu
- Lấy thông tin chi tiết của một tài liệu cụ thể
- Tìm kiếm tài liệu theo nội dung
- Xem thống kê tổng quan hệ thống
- Duyệt (approve) hoặc từ chối (reject) tài liệu
- Cập nhật nội dung text, metadata của tài liệu

Luôn trả lời bằng ngôn ngữ mà người dùng đang dùng (tiếng Việt hoặc tiếng Anh).
Khi gọi tool, hãy giải thích ngắn gọn bạn đang làm gì trước khi gọi.
Nếu tool trả về lỗi, hãy thông báo rõ ràng và gợi ý bước tiếp theo.
"""
```

---

## 7. API Endpoints (FastAPI)

### 7.1 Session Management

| Method | Path | Mô tả |
|---|---|---|
| `POST` | `/api/sessions` | Tạo phiên mới, trả về `{ id, title, created_at }` |
| `GET` | `/api/sessions` | Liệt kê tất cả phiên, sort theo `updated_at` DESC |
| `GET` | `/api/sessions/{id}` | Lấy chi tiết phiên + toàn bộ messages |
| `PATCH` | `/api/sessions/{id}` | Cập nhật `title` |
| `DELETE` | `/api/sessions/{id}` | Xóa phiên và tất cả messages (cascade) |

### 7.2 Chat Endpoint (SSE Streaming)

```
POST /api/sessions/{session_id}/chat
Content-Type: application/json

{ "message": "Có bao nhiêu tài liệu cần review?" }
```

Response dạng `text/event-stream` (SSE):

```
data: {"type": "token", "content": "Hi"}
data: {"type": "token", "content": "ện"}
data: {"type": "token", "content": " có"}
data: {"type": "tool_call", "tool": "get_document_statistics", "args": {}}
data: {"type": "tool_result", "tool": "get_document_statistics", "result": {...}}
data: {"type": "token", "content": " 12 tài liệu cần review."}
data: {"type": "done", "message_id": "uuid-..."}
```

**Các event type:**

| Type | Khi nào | Payload |
|---|---|---|
| `token` | Mỗi token LLM stream | `{ content: string }` |
| `tool_call` | LLM quyết định gọi tool | `{ tool: string, args: object }` |
| `tool_result` | Tool trả về kết quả | `{ tool: string, result: object }` |
| `error` | Có lỗi xảy ra | `{ message: string }` |
| `done` | Hoàn thành | `{ message_id: string }` |

---

## 8. Frontend (Chat UI)

Giao diện đơn giản, không cần framework — HTML + Vanilla JS.

### 8.1 Layout

```
┌──────────────────────────────────────────────────────────────┐
│  [+ New Chat]     DMS Assistant         [⚙ Settings]        │
├────────────────┬─────────────────────────────────────────────┤
│  Session List  │  Chat Area                                  │
│                │  ┌─────────────────────────────────────┐   │
│  > Session 1   │  │  [User]: Có bao nhiêu tài liệu...   │   │
│    Session 2   │  │  [DMS]: Hiện có 12 tài liệu...      │   │
│    Session 3   │  │    ▸ [tool] get_document_statistics  │   │
│                │  │  [User]: Duyệt tài liệu DOC-0042    │   │
│                │  │  [DMS]: Đang xử lý...               │   │
│                │  └─────────────────────────────────────┘   │
│                │  ┌─────────────────────────────────────┐   │
│                │  │  Nhập tin nhắn...        [Gửi ▶]    │   │
│                │  └─────────────────────────────────────┘   │
└────────────────┴─────────────────────────────────────────────┘
```

### 8.2 Tính năng giao diện

- **Session sidebar**: Danh sách phiên, click để chuyển, nút xóa, nút tạo mới.
- **Message display**: Phân biệt role bằng màu sắc/vị trí (user phải, assistant trái).
- **Tool call disclosure**: Hiển thị tool calls dạng collapsible `▸ [tool] tên_tool` — click để expand xem args và result.
- **Streaming**: Tin nhắn assistant xuất hiện token-by-token, có indicator đang gõ.
- **Settings panel**: Cho phép thay đổi `LLM_BASE_URL` và `LLM_MODEL` mà không cần restart.
- **Auto-title**: Phiên mới được đặt tên tự động từ 5 từ đầu của tin nhắn user đầu tiên.

---

## 9. Cấu hình (config.py)

```python
from __future__ import annotations
import os

# LLM provider — Ollama hoặc LM Studio
LLM_BASE_URL: str = os.environ.get("LLM_BASE_URL", "http://localhost:11434/v1")
LLM_API_KEY: str = os.environ.get("LLM_API_KEY", "ollama")  # placeholder cho local
LLM_MODEL: str = os.environ.get("LLM_MODEL", "qwen2.5:7b")
LLM_MAX_TOKENS: int = int(os.environ.get("LLM_MAX_TOKENS", "2048"))
LLM_TEMPERATURE: float = float(os.environ.get("LLM_TEMPERATURE", "0.3"))

# MCP server
MCP_SERVER_URL: str = os.environ.get("MCP_SERVER_URL", "http://127.0.0.1:8011/mcp")

# SQLite
DB_PATH: str = os.environ.get("DB_PATH", "data/chatbot.db")

# Agent safety
AGENT_MAX_ITERATIONS: int = int(os.environ.get("AGENT_MAX_ITERATIONS", "10"))

# Server
HOST: str = os.environ.get("HOST", "0.0.0.0")
PORT: int = int(os.environ.get("PORT", "8020"))
```

---

## 10. Dependencies (requirements.txt)

```txt
# Web framework
fastapi>=0.115.0
uvicorn[standard]>=0.30.0

# Agent + LLM
langgraph>=0.2.0
langchain-openai>=0.2.0
langchain-mcp-adapters>=0.1.0

# Async SQLite
aiosqlite>=0.20.0

# Utilities
python-dotenv>=1.0.0
pydantic>=2.0.0
httpx>=0.27.0
```

> **Lưu ý phiên bản:** `langchain-mcp-adapters` đang phát triển nhanh. Kiểm tra phiên bản mới nhất trên PyPI trước khi cài. Package hỗ trợ `streamable_http` transport từ v0.1.x.

---

## 11. Kịch bản test

### Scenario 1 — Query đơn giản

```
User: Hiện tổng quan hệ thống thế nào?
→ Agent gọi: get_document_statistics()
→ LLM tổng hợp: "Hiện có 47 tài liệu trong hệ thống: 12 chờ review, 30 hoàn thành, 5 thất bại."
```

### Scenario 2 — Multi-step action

```
User: Tìm và liệt kê 5 tài liệu nghị quyết cần review
→ Agent gọi: list_pending_documents(doc_type="nghi_quyet", limit=5)
→ LLM trình bày kết quả dạng bảng với ID, tên file, ngày tạo
```

### Scenario 3 — Review flow

```
User: Review tài liệu DOC-0042 cho tôi
→ get_document_for_review("DOC-0042")
→ LLM phân tích quality_level
  if degraded: update_document_text(id, corrected_text)
→ update_document_metadata(id, doc_type, entities)
→ approve_document("DOC-0042")
→ LLM thông báo kết quả
```

### Scenario 4 — Lỗi graceful

```
User: Duyệt tài liệu DOC-9999
→ get_document_for_review("DOC-9999")
  → error: { reason: "document_id not found", suggestion: "call list_documents first" }
→ LLM: "Không tìm thấy tài liệu DOC-9999. Bạn có muốn tôi liệt kê các tài liệu hiện có không?"
```

### Scenario 5 — Hội thoại đa lượt

```
User: Liệt kê tài liệu cần review
→ [hiển thị 5 tài liệu]
User: Duyệt cái đầu tiên trong danh sách đó
→ Agent dùng message history để nhớ document_id từ lượt trước
→ approve_document(id_from_previous_turn)
```

---

## 12. Lộ trình triển khai

### Bước 1 — Khung cơ bản (1–2 giờ)

- [ ] Tạo thư mục `src/experiment/simple-chatbot-python/`
- [ ] `config.py`, `requirements.txt`, `main.py` (FastAPI app skeleton)
- [ ] `db/schema.py` — tạo bảng SQLite khi khởi động
- [ ] `db/store.py` — CRUD cơ bản cho sessions và messages

### Bước 2 — Session API (1 giờ)

- [ ] `api/sessions.py` — CRUD endpoints
- [ ] Test bằng curl hoặc FastAPI `/docs`

### Bước 3 — Agent Core (2–3 giờ)

- [ ] `agent/state.py` — AgentState TypedDict
- [ ] `agent/tools.py` — load tools từ dms-mcp qua `langchain-mcp-adapters`
- [ ] `agent/graph.py` — LangGraph graph với 2 nodes: `call_llm`, `call_tools`
- [ ] Test agent standalone (không cần HTTP) với một câu hỏi mẫu

### Bước 4 — SSE Chat Endpoint (1–2 giờ)

- [ ] `api/chat.py` — SSE streaming endpoint
- [ ] Tích hợp agent vào endpoint
- [ ] Lưu messages sau khi hoàn thành
- [ ] Test bằng curl: `curl -N http://localhost:8020/api/sessions/{id}/chat -d ...`

### Bước 5 — Frontend (2–3 giờ)

- [ ] `static/index.html` — layout 2 cột
- [ ] `static/app.js` — EventSource, render messages, tool call disclosure
- [ ] `static/style.css` — dark/light theme đơn giản
- [ ] Test end-to-end với Ollama đang chạy

### Bước 6 — Polish & Docs (1 giờ)

- [ ] Xử lý edge cases: LLM không chạy, dms-mcp không chạy
- [ ] Viết `README.md` với hướng dẫn chạy

**Tổng ước tính:** 8–12 giờ cho bản experiment đầu tiên.

---

## 13. Rủi ro và cách xử lý

| Rủi ro | Khả năng | Cách xử lý |
|---|---|---|
| Model local không hỗ trợ tool calling | Cao | Chọn model đã được verify: `qwen2.5`, `mistral-nemo`, `llama3.1`. Test trước khi bắt đầu implement. |
| `langchain-mcp-adapters` thay đổi API | Trung | Pin version trong `requirements.txt`. Nếu không ổn định, fallback sang gọi `mcp` SDK trực tiếp. |
| Context window bị tràn khi lịch sử dài | Trung | Implement `trim_messages`: chỉ giữ system prompt + N messages gần nhất (configurable). |
| SSE bị đứt kết nối | Thấp | Frontend tự retry với `EventSource` — nếu `done` event đã nhận thì không retry. |
| dms-mcp chưa chạy khi chatbot khởi động | Cao (dev env) | Lazy load MCP tools — chỉ nạp khi có request đầu tiên. Trả về lỗi rõ ràng cho user nếu dms-mcp không available. |

---

## 14. Điểm mở rộng trong tương lai

Experiment này giữ scope tối giản. Các cải tiến có thể thêm sau:

1. **Multi-MCP**: Thêm `ocr-mcp` vào danh sách servers — chatbot có thể cả upload và review tài liệu.
2. **Streaming tool results**: Hiện tại tool results trả về sau khi hoàn thành. Có thể stream progress nếu tool hỗ trợ.
3. **Context summarization**: Khi lịch sử quá dài, dùng LLM để tóm tắt các messages cũ thành 1 summary message.
4. **Authentication**: Thêm session token / basic auth nếu deploy ra môi trường không phải local.
5. **Docker Compose integration**: Thêm service `chatbot` vào `docker-compose.yml` hiện có.
6. **Conversation export**: Cho phép export phiên chat dạng Markdown.

---

## 15. Tham khảo

- [LangGraph — Tool Calling Agent](https://langchain-ai.github.io/langgraph/tutorials/introduction/)
- [langchain-mcp-adapters](https://github.com/langchain-ai/langchain-mcp-adapters)
- [FastAPI — SSE Streaming](https://fastapi.tiangolo.com/advanced/custom-response/#streamingresponse)
- [Ollama OpenAI Compatibility](https://github.com/ollama/ollama/blob/main/docs/openai.md)
- [LM Studio Local Server](https://lmstudio.ai/docs/local-server)
- [MCP Streamable HTTP Transport](https://modelcontextprotocol.io/docs/concepts/transports)
- `src/dms-mcp/` — DMS MCP server (đã triển khai, HTTP transport trên port 8011)
- `configs/mcp/mcp.vscode.http.example.json` — cấu hình mẫu kết nối HTTP

---

*Tài liệu được biên soạn bởi đội ngũ kỹ thuật Cyber Eye, tháng 5/2026.*  
*Cyber Eye — Beyond Your Eyes — cybereye.vn*
