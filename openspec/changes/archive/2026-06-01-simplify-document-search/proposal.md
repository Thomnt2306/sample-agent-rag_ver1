## Why

The current document search in `dms-engine` uses SQLite FTS5 virtual tables with triggers, which adds maintenance complexity and has caused issues with Vietnamese diacritic matching. The search also lacks a signer filter (người ký) despite the field being stored, and the fields covered by keyword search are inconsistent with what users need to search across.

## What Changes

- **Remove FTS5** (`documents_fts` virtual table, all associated triggers, and `search_mode` parameter). Replace with pure `LIKE`-based keyword search across the relevant text fields.
- **Add `signer` filter** to `GET /api/documents/search` (partial LIKE match, mirroring the existing `issuing_org` filter).
- **Expand keyword search fields**: when `q` is provided, search across `subject`, `doc_number`, `extracted_text`, `summarized_text`, `document_code`, `dossier_code`.
- **Update `dms-mcp`**: `search_documents` tool and `client.py` to add the `signer` parameter and remove `search_mode`.
- **BREAKING**: Remove `search_mode` query parameter from `GET /api/documents/search`.

## Capabilities

### New Capabilities

- `document-search-signer-filter`: Filter search results by signer name (partial match, same behaviour as `issuing_org`).

### Modified Capabilities

- `dms-search`: Keyword search logic changes — remove FTS5 path, use LIKE across six fields (`subject`, `doc_number`, `extracted_text`, `summarized_text`, `document_code`, `dossier_code`); remove `search_mode` parameter; response no longer returns `search_mode_used` / `warning` fields.
- `dms-mcp`: MCP `search_documents` tool gains `signer` parameter and drops `search_mode`.

## Impact

- `src/dms-engine/Data/DocumentRepository.cs` — rewrite `ExecuteAdvancedSearchQuery`, `AddSearchParams`, `SearchDocuments`
- `src/dms-engine/Controllers/DocumentsController.cs` — add `signer` param, remove `search_mode`
- `src/dms-engine/Migrations/` — new migration to drop FTS5 virtual table and triggers
- `src/dms-mcp/client.py` — add `signer` param, remove `search_mode`
- `src/dms-mcp/tools/documents.py` — update `search_documents` tool signature and docstring
- No changes to the SQLite schema for `documents` table (signer column already exists)
