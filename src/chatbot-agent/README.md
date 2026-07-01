# AX Chatbot — chatbot-agent

Stateless AI agent service built with **FastAPI** + **LangGraph**. Receives chat messages from `chatbot-man`, executes LangGraph agent steps (with access to MCP tools), and streams the response back as Server-Sent Events (SSE).

---

## Architecture

```
src/chatbot-agent/
├── main.py          ← FastAPI app, lifespan, routes
├── config.py        ← Settings loaded from env / .env file
├── agent/
│   ├── graph.py     ← LangGraph StateGraph definition
│   ├── nodes.py     ← Agent node implementations (LLM call, tool execution)
│   └── state.py     ← TypedDict state schema
└── api/
    └── routes.py    ← POST /chat/stream  (SSE endpoint)
```

The agent is **stateless** — conversation history is passed in on every request from `chatbot-man`. No database is used by this service.

---

## API

### `POST /chat/stream`

Streams the agent's response as SSE events.

**Request body (JSON):**
```json
{
  "session_id": "uuid",
  "messages": [
    { "role": "user", "content": "Tóm tắt tài liệu 123-nqcp" }
  ],
  "config": {
    "model": "gpt-4o-mini",
    "temperature": 0.3
  }
}
```

**SSE event types:**
| Event | Payload | Description |
|-------|---------|-------------|
| `token` | `{"text": "..."}` | Streaming token from LLM |
| `tool_call` | `{"name": "...", "args": {...}}` | Tool invocation start |
| `tool_result` | `{"name": "...", "result": "..."}` | Tool result |
| `done` | `{"usage": {...}}` | Stream complete |
| `error` | `{"message": "..."}` | Error event |

### `GET /health`

Returns `{"status": "ok"}`.

---

## MCP Tool integration

The agent loads tools from MCP servers at startup. MCP server endpoints are configured via environment variables (see below). The agent uses the `mcp` Python SDK to connect and register tools as LangGraph tool nodes.

Supported MCP servers:
- **dms-mcp** — document search, OCR extraction, DMS CRUD
- **ocr-mcp** (optional) — raw OCR engine access

---

## Configuration

All configuration is via environment variables (or a `.env` file at project root).

| Variable | Default | Description |
|----------|---------|-------------|
| `CHATBOT_AGENT_HOST` | `0.0.0.0` | Listen host |
| `CHATBOT_AGENT_PORT` | `8000` | Listen port |
| `LLM_PROVIDER` | `openai` | LLM provider (`openai`, `azure`, `lmstudio`) |
| `LLM_MODEL` | `gpt-4o-mini` | Default model name |
| `LLM_API_KEY` | — | API key (OpenAI / Azure) |
| `LLM_BASE_URL` | — | Override base URL (e.g. LM Studio `http://localhost:1234/v1`) |
| `LLM_TEMPERATURE` | `0.3` | Default temperature |
| `MCP_DMS_URL` | `http://dms-mcp:8001` | dms-mcp MCP server URL |
| `MCP_OCR_URL` | — | ocr-mcp MCP server URL (optional) |
| `LOG_LEVEL` | `INFO` | Python log level |

---

## Running locally

### Prerequisites

- Python 3.11+
- `pip` or `uv`

### Steps

```bash
cd src/chatbot-agent

# Install dependencies
pip install -r requirements.txt

# Copy and edit env
cp ../../configs/mcp/mcp.vscode.example.json .env  # or create .env manually

# Run
uvicorn main:app --host 0.0.0.0 --port 8000 --reload
```

---

## Running with Docker Compose

```bash
docker compose up chatbot-agent
```

The service is defined in `docker-compose.yml` at the repo root. It depends on `dms-mcp` for tool access.

---

## Development tips

- **Hot reload**: `uvicorn main:app --reload` watches for file changes.
- **Tracing**: If `LANGFUSE_SECRET_KEY` / `LANGFUSE_PUBLIC_KEY` env vars are set, LangGraph traces are sent to Langfuse automatically.
- **Standalone test**: `POST http://localhost:8000/chat/stream` with a JSON body — no `chatbot-man` needed.
