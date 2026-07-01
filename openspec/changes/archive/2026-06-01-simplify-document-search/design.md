## Context

`dms-engine` stores documents in SQLite with a `documents` table. The current search implementation maintains a parallel FTS5 virtual table (`documents_fts`) kept in sync via three database triggers (insert/update/delete). When a keyword query is submitted, the API performs an FTS5 `MATCH` joined back to `documents`, then UNIONs with a LIKE scan of code fields (`dossier_code`, `document_code`, `doc_number`). The `search_mode` parameter was introduced to allow future "semantic" search but has never been implemented beyond falling back to keyword.

The signer field (`signer`, stored since migration `20260528025637`) is present in `DocumentRecord` but not yet exposed as a search filter. The issuing organisation filter (`issuing_org`) already uses a LIKE partial-match pattern; signer should mirror it exactly.

## Goals / Non-Goals

**Goals:**
- Remove the FTS5 virtual table, triggers, and all FTS-related SQL from the search code path.
- Implement keyword search using `LIKE` across: `subject`, `doc_number`, `extracted_text`, `summarized_text`, `document_code`, `dossier_code`.
- Add `signer` as an optional filter parameter (partial LIKE match) to `GET /api/documents/search`.
- Remove `search_mode` parameter from the API and MCP tool (breaking change, documented).
- Remove `search_mode_used` and `warning` from the search response.
- Update `dms-mcp` `client.py` and `tools/documents.py` to reflect the new API contract.
- Add an EF Core migration to drop the FTS5 table and triggers from the database.

**Non-Goals:**
- Implementing semantic / vector search.
- Changing pagination, sort order, or any other existing search parameters.
- Adding FTS5 back in a future migration (out of scope for this change).
- Modifying the `documents` table schema (no column additions/removals).

## Decisions

### D1 — Pure LIKE search instead of FTS5

**Decision:** Replace the FTS5 MATCH + UNION approach with a single `LIKE` query covering all six text fields using `OR`.

**Rationale:** FTS5 in SQLite requires careful tokenizer tuning for Vietnamese (diacritics, tones). A `LIKE '%term%'` query is simpler, predictable, and sufficient for document catalogs that typically hold hundreds to low-thousands of records. Maintenance burden of keeping the virtual table in sync with triggers is eliminated.

**Alternative considered:** Keep FTS5 and fix the tokenizer. Rejected because it requires a custom SQLite extension and complicates the Docker image; benefit is not worth the cost at current data scale.

### D2 — Keyword fields

**Decision:** When `q` is provided, generate: `(d.subject LIKE @q OR d.doc_number LIKE @q OR d.extracted_text LIKE @q OR d.summarized_text LIKE @q OR d.document_code LIKE @q OR d.dossier_code LIKE @q)` with `@q = '%{term}%'`.

**Rationale:** These are the six fields that users care about when searching for a document by content or identifier, per the requirement. `filename` and `id` are already queryable by `GetById`; no need to include them here.

### D3 — Signer filter as partial LIKE match

**Decision:** `signer` filter uses `d.signer LIKE @signer` with `@signer = '%{value}%'`, identical to `issuing_org`.

**Rationale:** Signer names may be partial (e.g., "Nguyễn") and users should be able to find documents without knowing the full name. Exact-match would be too strict.

### D4 — Migration to drop FTS5 artifacts

**Decision:** Add a new EF Core migration that runs `DROP TRIGGER IF EXISTS` and `DROP TABLE IF EXISTS documents_fts`. Down migration recreates them.

**Rationale:** The live SQLite database has the virtual table and triggers from the initial migration. A proper migration ensures the database state is consistent after deployment and rollback is possible.

### D5 — Remove `search_mode_used` / `warning` from response

**Decision:** The search endpoint response drops `search_mode_used` and `warning` keys.

**Rationale:** These fields only existed to communicate fallback from semantic to keyword mode. With `search_mode` removed, they have no meaning.

## Risks / Trade-offs

- **Performance regression on large datasets** → LIKE `%term%` cannot use a B-tree index. For the current expected data size (< 10 000 documents) this is acceptable. If the table grows significantly, a covering index on frequently searched fields or a proper FTS solution should be re-evaluated.
- **Breaking API change** → Clients using `search_mode` or reading `search_mode_used` / `warning` will break silently (unknown query param ignored by ASP.NET; missing response keys). `dms-mcp` is the only known consumer and will be updated in the same PR.
- **FTS5 data loss on rollback** → If the migration is rolled back, the FTS5 table is re-created empty. A full-rebuild trigger script would be needed for a production rollback. Acceptable for this POC project.

## Migration Plan

1. Add EF Core migration `DropFts5Table` to drop the virtual table and triggers.
2. Update `DocumentRepository.cs` — rewrite `ExecuteAdvancedSearchQuery` and `AddSearchParams`.
3. Update `DocumentsController.cs` — add `signer`, remove `search_mode`.
4. Update `dms-mcp/client.py` and `tools/documents.py`.
5. Run `dotnet ef database update` (or let the app auto-migrate on startup).
6. Rollback: `dotnet ef database update <previous-migration>` restores triggers and table.

## Open Questions

- None. All decisions are resolved above.
