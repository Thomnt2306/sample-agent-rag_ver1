## Why

The AI Agent demo system requires a real Document Management System (DMS) engine to act as the storage and lifecycle management layer for documents processed by OCR. Without a working DMS, neither the single-agent nor multi-agent phases can demonstrate meaningful end-to-end workflows. Building this now unblocks Phase 2 and Phase 3 of the demo roadmap.

## What Changes

- Introduce a new `dms-engine` service: a standalone, Dockerized web application providing document CRUD, file storage, OCR integration, and a GUI demo interface
- New HTTP REST API for document intake, retrieval, update, deletion, and full-text search
- SQLite-backed persistence for document metadata, extracted text, entities, and status
- File storage for uploaded documents (PDF and images) with path-safe access
- Built-in web GUI for demo purposes: split-pane view (document preview left, metadata/text right)
- Integration hook to call the `ocr-engine` service for text extraction after upload
- Docker packaging consistent with the `ocr-engine` service

## Capabilities

### New Capabilities

- `dms-document-crud`: Create, read, update, delete document records including file upload and metadata management
- `dms-ocr-integration`: Trigger OCR extraction on uploaded documents by calling the ocr-engine service and storing results (text, confidence score, entities) back to the document record
- `dms-search`: Full-text search across extracted document content
- `dms-gui`: Web-based demo GUI with split-pane document viewer (PDF/image preview on left, extracted text and metadata on right)
- `dms-docker`: Docker packaging and compose integration for the DMS engine service

### Modified Capabilities

<!-- No existing specs require requirement-level changes -->

## Impact

- **New service:** `src/dms-engine/` — new top-level service alongside `src/ocr-service/`
- **Docker Compose:** `docker-compose.yml` gains a `dms-engine` service entry
- **OCR service dependency:** DMS engine calls `ocr-engine` HTTP API (`POST /extract`) after document upload
- **Data directory:** `data/dms/` for uploaded files and SQLite database
- **MCP layer (future):** The `dms-mcp` server (Phase 1 MCP work) will call this engine's REST API — keeping that interface stable is important
- **No changes** to existing `ocr-service`, `ocr_dms_lab` MCP server, or agent layer code
