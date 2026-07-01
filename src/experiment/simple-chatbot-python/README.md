# DMS Chatbot — Simple Python Experiment

Web chatbot cho phép tương tác với hệ thống DMS bằng ngôn ngữ tự nhiên (tiếng Việt và tiếng Anh), thông qua một LangGraph ReAct agent gọi tools từ `dms-mcp` server.

## Prerequisites

| Thành phần | Yêu cầu |
|---|---|
| Python | 3.11+ |
| LLM local | Ollama (`http://localhost:11434`) hoặc LM Studio (`http://localhost:1234`) |
| `dms-mcp` | Đang chạy trên port 8011 |
| `dms-engine` | Đang chạy trên port 8080 |

### Models đã verify hỗ trợ tool calling

| Model | Provider | Ghi chú |
|---|---|---|
| `qwen2.5:7b` | Ollama | Khuyến nghị — hỗ trợ tiếng Việt tốt |
| `qwen2.5:14b` | Ollama | Tốt hơn, cần VRAM nhiều hơn |
| `mistral-nemo:12b` | Ollama | Tool calling mạnh, context dài |
| `llama3.1:8b` | Ollama | Baseline tốt |

> **Lưu ý:** Không phải mọi model đều hỗ trợ tool calling. Kiểm tra bằng `ollama show <model> --modelfile`.

## Cài đặt

```bash
cd src/experiment/simple-chatbot-python

# Tạo virtual environment (khuyến nghị)
python -m venv .venv
.venv\Scripts\activate      # Windows
# source .venv/bin/activate  # Linux/macOS

# Cài dependencies
pip install -r requirements.txt
```

## Cấu hình

Copy `.env.example` hoặc tạo `.env`:

```env
LLM_BASE_URL=http://localhost:11434/v1
LLM_API_KEY=ollama
LLM_MODEL=qwen2.5:7b
LLM_MAX_TOKENS=2048
LLM_TEMPERATURE=0.3
LLM_HISTORY_LIMIT=20
MCP_SERVER_URL=http://127.0.0.1:8011/mcp
DB_PATH=data/chatbot.db
AGENT_MAX_ITERATIONS=10
HOST=0.0.0.0
PORT=8020
```

Hoặc có thể override trực tiếp qua Settings panel trong giao diện.

## Chạy

```bash
# Từ thư mục src/experiment/simple-chatbot-python/
python main.py
```

Mở trình duyệt: [http://localhost:8020](http://localhost:8020)

## Chạy bằng Docker

Từ thư mục root của repo:

```bash
docker compose up -d --build simple-chatbot
```

Ứng dụng chatbot chạy tại: [http://localhost:8020](http://localhost:8020)

Swagger UI: [http://localhost:8020/docs](http://localhost:8020/docs)

> `simple-chatbot` phụ thuộc `dms-mcp` trong `docker-compose.yml`, và mặc định gọi LLM local qua `http://host.docker.internal:11434/v1`.

## API Docs

FastAPI tự sinh Swagger UI tại: [http://localhost:8020/docs](http://localhost:8020/docs)

## Cấu trúc thư mục

```
.
├── main.py              # FastAPI entry point
├── config.py            # Cấu hình từ env
├── requirements.txt
├── agent/
│   ├── state.py         # AgentState TypedDict
│   ├── tools.py         # MCP tool loader (langchain-mcp-adapters)
│   └── graph.py         # LangGraph ReAct graph
├── api/
│   ├── sessions.py      # CRUD session endpoints
│   └── chat.py          # SSE streaming chat endpoint
├── db/
│   ├── schema.py        # SQLite table definitions
│   └── store.py         # Async CRUD functions
└── static/
    ├── index.html       # Chat UI
    ├── app.js           # SSE client, session management
    └── style.css
```

## Luồng xử lý

1. User gửi tin nhắn → `POST /api/sessions/{id}/chat`
2. Backend persist user message, load lịch sử phiên
3. LangGraph agent gọi LLM với tool schema từ `dms-mcp`
4. LLM quyết định gọi tool → agent thực thi → loop đến khi có final answer
5. Events stream qua SSE (`token`, `tool_call`, `tool_result`, `done`)
6. Backend persist assistant message, frontend cập nhật UI real-time

## Kịch bản test

```
"Hiện tổng quan hệ thống thế nào?"
"Tìm 5 tài liệu nghị quyết cần review"
"Duyệt tài liệu DOC-0042"
"Từ chối tài liệu DOC-0031 vì ảnh scan mờ"
```

---

## Observability với Langfuse

Chatbot tích hợp [Langfuse](https://langfuse.com) để trace toàn bộ workflow agent — bao gồm LLM calls, tool calls, token usage, latency, và TTFT (time-to-first-token).

### Khởi động Langfuse (self-hosted)

```bash
# Từ thư mục root của repo
docker compose --profile observability up -d langfuse langfuse-db
```

Langfuse UI: [http://localhost:3000](http://localhost:3000)
Tài khoản mặc định: `admin@example.com` / `admin123`

### Cấu hình env vars

Thêm vào `.env` (hoặc docker-compose environment):

```env
LANGFUSE_ENABLED=true
LANGFUSE_HOST=http://localhost:3000

# Lấy từ Langfuse UI → Settings → API Keys
LANGFUSE_PUBLIC_KEY=lf-pk-...
LANGFUSE_SECRET_KEY=lf-sk-...
```

> Khi chạy trong Docker Compose, dùng `http://langfuse:3000` thay cho `http://localhost:3000`.

### Metrics được thu thập

| Metric | Mô tả |
|---|---|
| Trace per turn | Mỗi lượt hội thoại = 1 trace với session_id |
| Prompt / Completion tokens | Token usage của từng LLM call |
| Total latency | Thời gian từ đầu đến cuối mỗi turn |
| TTFT (ms) | Thời gian nhận token đầu tiên từ LLM |
| Tool call spans | Input args + output result của mỗi MCP tool call |

### Graceful degradation

Nếu `LANGFUSE_ENABLED=false` hoặc keys không được cấu hình, chatbot hoạt động bình thường mà không gửi bất kỳ dữ liệu nào đến Langfuse. Không cần khởi động lại service để bật/tắt tracing.

---

*Cyber Eye — Beyond Your Eyes — cybereye.vn*
