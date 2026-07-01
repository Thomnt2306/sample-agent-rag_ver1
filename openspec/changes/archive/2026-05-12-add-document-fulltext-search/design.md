## Context

The DMS Engine is an ASP.NET Core Razor Pages + REST API application backed by SQLite. OCR-processed documents have their extracted text stored in the `documents` table and indexed in a SQLite FTS5 virtual table (`documents_fts`). A backend search method (`DocumentRepository.SearchDocuments`) and a REST endpoint (`GET /api/documents/search?q=`) exist but are not exposed in the UI.

The Razor Pages frontend currently provides document listing (`Pages/Index.cshtml`), upload, and a detail view (`Pages/View.cshtml`). There is no search form or search results page.

## Goals / Non-Goals

**Goals:**
- Add a search bar to the existing index page that lets users initiate a text search.
- Add a dedicated Search Razor Page (`Pages/Search.cshtml`) that renders paginated search results with a text snippet per document.
- Extend `GET /api/documents/search` to accept `limit`/`offset` for pagination and return a `snippet` field (≤200 chars of context around the match) plus `total` result count.
- Keep all changes additive — no breaking changes to existing API or page behaviour.

**Non-Goals:**
- Changing the FTS5 schema, adding new indexes, or altering migration files.
- Advanced search operators, faceting, or relevance tuning beyond FTS5 defaults.
- Full-text highlighting in the document View page.
- Authentication / authorisation changes.

## Decisions

### 1 — Snippet generation in the repository layer

**Decision:** Generate snippets inside `DocumentRepository` using SQLite's built-in `snippet()` FTS5 function rather than in C# string manipulation.

**Rationale:** `snippet()` is fast (single SQL pass), preserves match boundaries accurately, and keeps snippet logic close to the FTS query so it stays consistent with what FTS5 considers a match. A C# post-processing alternative would require re-parsing `ExtractedText`, adding complexity and potentially mis-highlighting tokenised terms.

**Alternative considered:** Return full `ExtractedText` and truncate in the Razor view — rejected because transmitting full text over the wire for list views is wasteful and the view layer should not implement text logic.

### 2 — Separate Search page vs. filter on Index

**Decision:** Add a dedicated `Pages/Search.cshtml` page (route `/search?q=...`) rather than toggling between list and search results on the same Index page.

**Rationale:** Clean URL semantics (linkable/shareable search results), simpler page model (`SearchModel` is read-only with no upload handler), and avoids adding conditional rendering complexity to `IndexModel`. The search bar on Index simply navigates to `/search?q=...`.

**Alternative considered:** Inline search results on the Index page via a query-string toggle — rejected because the Index page already handles upload POST; mixing these concerns inflates the page model.

### 3 — Pagination via query parameters

**Decision:** Add optional `limit` (default 20, max 100) and `offset` (default 0) query parameters to `GET /api/documents/search`, matching the existing pattern used by `GET /api/documents`.

**Rationale:** Consistent with existing API conventions, simple to implement, and sufficient for the initial feature scope. Cursor-based pagination is not needed given expected dataset sizes.

### 4 — Search bar implementation (server-side GET)

**Decision:** The search bar on Index renders as a standard HTML `<form method="get" action="/search">` — no JavaScript or fetch required.

**Rationale:** Maximises accessibility and compatibility, avoids client-side state management, and fits the existing Razor Pages pattern. Live / autocomplete search is a future enhancement.

## Risks / Trade-offs

- **FTS5 MATCH syntax exposure**: The `q` parameter is passed directly into the FTS5 MATCH clause via a parameterised query, which is safe from injection but means malformed FTS5 syntax (e.g., unmatched quotes) can produce a SQLite exception. → Mitigation: catch `Microsoft.Data.Sqlite.SqliteException` in `SearchDocuments` and return an empty result with a `400 Bad Request` from the controller.
- **Performance on large datasets**: SQLite FTS5 is single-writer and not suitable for high-concurrency scenarios. → Acceptable for the current prototype scope; noted for future migration to a dedicated search service.
- **Snippet quality**: The default `snippet()` parameters may produce noisy excerpts for documents with dense repetitive text. → Low risk for initial delivery; tunable later via FTS5 `snippet()` parameters.

## Migration Plan

1. No database schema changes required — FTS5 table already exists.
2. Deploy updated application binary. Existing documents are searchable immediately.
3. Rollback: revert to previous binary; no data migration needed.

## Open Questions

- Should search results be scoped by `status = 'done'` only (i.e., exclude pending/error documents)? → Defaulting to searching all statuses for now; can add a filter param later.
