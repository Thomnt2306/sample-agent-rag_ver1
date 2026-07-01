## Context

The DMS engine is a new standalone microservice that acts as the document storage and lifecycle management layer for the AI Agent demo system. Currently there is no dedicated DMS service — only the `ocr_dms_lab` prototype MCP server which simulates DMS behavior in-memory with a JSON file. This design replaces that gap with a real, runnable service.

The service needs to support:
- File upload and persistent storage (PDF, JPEG, PNG)
- Document CRUD via REST API
- Asynchronous OCR integration (calls `ocr-engine` after upload)
- Full-text search across extracted content
- A web-based GUI suitable for demo use, with split-pane document viewing

Constraints:
- Must be Dockerized and consistent with the `ocr-engine` packaging pattern
- SQLite as the only database (no external DB server)
- Must not require cloud APIs or GPU to run locally
- The REST API shape must remain stable for the future `dms-mcp` MCP server to consume
- The `ocr-engine` service is already built and provides `POST /extract` — DMS calls it via HTTP

---

## Goals / Non-Goals

**Goals:**
- A fully functional DMS REST API (CRUD + search)
- File upload with local filesystem storage under `data/dms/uploads/`
- Automatic OCR trigger on document upload (non-blocking background call to `ocr-engine`)
- SQLite persistence for all document metadata, extracted text, confidence score, entities
- Web GUI with split-pane viewer for demo: PDF/image on left, metadata/text on right
- Docker container (`dms-engine`) with a `docker-compose.yml` entry
- Consistent document status lifecycle: `pending → processing → completed / needs_review / failed`

**Non-Goals:**
- User authentication or multi-tenancy
- Vector search / semantic search (out of scope for Phase 1)
- Production-grade file storage (S3, object store) — local filesystem only
- Real-time push notifications (WebSocket) — polling is sufficient for demo
- PostgreSQL migration — SQLite is the final target for this POC
- PDF text layer extraction — OCR engine handles all extraction

---

## Decisions

### Decision 1: Language — ASP.NET Core / .NET 9 (not Python)

**Choice:** ASP.NET Core 9 (Minimal API + Razor Pages)

**Rationale:**
- .NET 9 is fast, strongly-typed, and has first-class support for file upload (`IFormFile`), HTTP client (`HttpClient`/`IHttpClientFactory`), and server-rendered HTML (Razor Pages) — all without third-party libraries
- `Microsoft.Data.Sqlite` provides synchronous and async SQLite access with full FTS5 support; no CGO or native build complexity
- Razor Pages for the GUI — server-rendered, no frontend build step, deployable as-is
- PDF.js (CDN, browser-side) for PDF preview in the split-pane viewer
- Docker image: `mcr.microsoft.com/dotnet/aspnet:9.0-alpine` for runtime, `mcr.microsoft.com/dotnet/sdk:9.0` for build stage → final image ~120MB, acceptable for demo
- The team works with Python in other services; ASP.NET Core is intentional differentiation, demonstrates polyglot architecture, and is a relevant production-grade skill
- Single self-contained binary publish (`dotnet publish -c Release`) makes the Docker production stage trivial

**Alternatives considered:**
- **Node.js 22 + Express**: Good iteration speed. Rejected in favor of .NET 9 — stronger typing, better tooling on Windows (Visual Studio / Rider), and more relevant to enterprise DMS contexts.
- **Go + html/template**: Single binary, ~10MB image. Rejected because SQLite CGO bindings add build complexity on Windows (MSYS2/MinGW required), slowing local dev.
- **Python + FastAPI**: Already used in `ocr-service`. Rejected to avoid the impression that the DMS is just another Python service — and to demonstrate the polyglot nature of microservices.

### Decision 2: GUI — Server-rendered Razor Pages + PDF.js

**Choice:** Razor Pages served by ASP.NET Core. PDF.js from CDN for browser-side PDF rendering. Image preview with native `<img>` tag.

**Rationale:**
- No frontend build step (no Webpack, Vite, React) — the GUI can be developed and demoed with only `dotnet run`
- Razor Pages is the idiomatic ASP.NET Core pattern for server-rendered HTML; tightly integrated with model binding and tag helpers
- PDF.js is the standard browser PDF renderer (used by Firefox) — handles most PDF variants reliably without a server-side PDF rasterizer
- Image rendering (JPEG/PNG) uses native browser `<img>`, no library needed

**Split-pane layout:** CSS Grid two-column layout. Left column: document preview (PDF or image). Right column: scrollable metadata panel (status badge, confidence score, entities table, full extracted text).

**Alternatives considered:**
- **Blazor Server**: Real-time SignalR-backed UI. Rejected — adds complexity (WebSocket dependency) not needed for a demo.
- **React SPA**: Build step required, overkill for a demo GUI.
- **HTMX + Alpine.js**: Would allow partial page updates. Rejected for complexity vs. benefit at demo scale.

### Decision 3: OCR Integration — Background async via `Task.Run` / fire-and-forget

**Choice:** After a document is registered (`status = pending`), the Minimal API endpoint responds immediately (HTTP 201) to the client. OCR processing is triggered via `_ = Task.Run(() => ocrService.ProcessAsync(documentId))` — a fire-and-forget background task on the .NET thread pool. Status is updated to `processing` during the call, then `completed`, `needs_review`, or `failed` on result.

**Rationale:**
- The file upload response is fast — the user does not wait for OCR to complete
- The GUI can poll `/api/documents/:id` and refresh the status indicator
- `Task.Run` fire-and-forget is idiomatic for short background work in ASP.NET Core at demo scale; no queue infrastructure needed
- `IHttpClientFactory` is used to call the `ocr-engine` service — avoids socket exhaustion and enables easy base URL configuration
- Confidence thresholds from the project spec are applied here: ≥0.85 → `completed`, 0.70–0.84 → `needs_review`, <0.70 → `failed`

**Alternatives considered:**
- **`IHostedService` background queue**: More robust for production. Rejected — overkill for demo scale.
- **Synchronous OCR during upload**: Rejected — upload would block for several seconds, poor UX.

### Decision 4: Database Schema

```sql
CREATE TABLE documents (
  id          TEXT PRIMARY KEY,  -- UUID v4
  filename    TEXT NOT NULL,
  file_path   TEXT NOT NULL,     -- relative to data/dms/uploads/
  mime_type   TEXT NOT NULL,
  doc_type    TEXT,              -- invoice, contract, report, etc. (nullable)
  status      TEXT NOT NULL DEFAULT 'pending',
  extracted_text TEXT,
  confidence  REAL,
  entities    TEXT,              -- JSON blob
  metadata    TEXT,              -- JSON blob (extensible)
  created_at  TEXT NOT NULL,
  updated_at  TEXT NOT NULL
);

CREATE VIRTUAL TABLE documents_fts USING fts5(
  id UNINDEXED,
  extracted_text,
  content='documents',
  content_rowid='rowid'
);
```

SQLite FTS5 is used for full-text search — no external search engine needed.

### Decision 5: REST API Shape

Stable interface that the future `dms-mcp` MCP server will consume:

| Method | Path | Description |
|---|---|---|
| `POST` | `/api/documents` | Upload document (multipart/form-data) |
| `GET` | `/api/documents` | List documents (filters: status, doc_type, limit, offset) |
| `GET` | `/api/documents/:id` | Get document by ID |
| `PATCH` | `/api/documents/:id` | Update document fields |
| `DELETE` | `/api/documents/:id` | Delete document and file |
| `GET` | `/api/documents/search` | Full-text search (`?q=...`) |
| `GET` | `/api/documents/:id/file` | Serve the raw file (for preview) |
| `GET` | `/health` | Health check |
| `GET` | `/` | Web GUI — document list |
| `GET` | `/view/:id` | Web GUI — split-pane document viewer |

### Decision 6: File Path Safety

All uploaded files are stored under `data/dms/uploads/` using the document UUID as filename prefix (e.g., `<uuid>-<sanitized-original-name>`). Path traversal is prevented by:
- Using `path.basename()` on the original filename before storing
- Never trusting user-supplied file paths for file system operations
- The file serve endpoint (`/api/documents/:id/file`) resolves the path from the DB record (UUID-keyed), not from a user-supplied path

---

## Risks / Trade-offs

| Risk | Mitigation |
|---|---|
| `ocr-engine` unavailable when DMS starts | Status remains `pending`; retry can be triggered via `PATCH /api/documents/:id` with `{"trigger_ocr": true}` |
| Large PDF upload blocks event loop during file write | `multer` uses streaming write — the event loop is not blocked |
| SQLite write contention if multiple uploads hit simultaneously | Acceptable for demo scale (single-user); WAL mode enabled (`PRAGMA journal_mode=WAL`) |
| PDF.js fails on some scanned PDFs (image-only, no text layer) | Expected — OCR extracts text; PDF.js just renders the visual preview |
| `Microsoft.Data.Sqlite` native lib on Alpine | Use `mcr.microsoft.com/dotnet/sdk:9.0` build stage + `dotnet publish --self-contained false`; runtime image `mcr.microsoft.com/dotnet/aspnet:9.0-alpine` includes required ICU/musl libs |
| Split-pane GUI layout on small screens | Demo is laptop/desktop only — no responsive CSS required |

---

## Migration Plan

1. Add `dms-engine` service to `docker-compose.yml` pointing to `src/dms-engine/`
2. Create `data/dms/uploads/` directory (or mount via Docker volume)
3. `docker compose up dms-engine` to start the service (the .NET SDK build stage runs `dotnet publish` inside Docker — no local .NET install required)
4. Existing `ocr_dms_lab` MCP server is **not removed** — it continues operating as a standalone MCP prototype; the new `dms-engine` operates independently and will later be fronted by `dms-mcp`

Rollback: Remove `dms-engine` from `docker-compose.yml`. No shared state is modified.

---

## Open Questions

- Should the `ocr-engine` URL be configurable via env var `OCR_ENGINE_URL` (default: `http://ocr-engine:8000`)? **→ Yes, use env var.**
- Should FTS5 triggers maintain the search index automatically, or rebuild on demand? **→ Use FTS5 triggers (insert/update/delete) for automatic sync.**
- Is a `doc_type` enum enforced or free-text? **→ Free-text for flexibility in demo.**
