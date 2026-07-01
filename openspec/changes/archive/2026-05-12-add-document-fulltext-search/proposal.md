## Why

The DMS currently stores and indexes extracted text from OCR-processed documents, and a backend FTS5-powered search endpoint (`GET /api/documents/search?q=`) already exists — but there is no user-facing search interface. Users cannot discover documents by their content without directly calling the API. Adding a GUI search form and improving the search API makes the system usable for its core purpose: finding documents by content.

## What Changes

- Add a **search bar** to the Documents index page (`Pages/Index.cshtml`) so users can type a query and see matching documents.
- Add a **Search Razor Page** (`Pages/Search.cshtml` + `Search.cshtml.cs`) that displays paginated search results with text snippets.
- Enhance `GET /api/documents/search` to support **pagination** (`limit`, `offset`) and return **text snippets** (short excerpts around matched terms) in results.
- Extend `DocumentRepository.SearchDocuments` to accept limit/offset and return total count alongside results.

## Capabilities

### New Capabilities

- `document-search-gui`: Razor Pages UI for searching documents by full-text query — search bar on index page, dedicated search results page showing filename, type, status, confidence, and a text snippet for each match.
- `document-search-api-enhancements`: Enhanced `GET /api/documents/search` API supporting pagination parameters (`limit`, `offset`) and returning per-result `snippet` (excerpt of matched text, truncated to ~200 chars) plus `total` count.

### Modified Capabilities

- `ocr-extract-fulltext`: No requirement changes — existing FTS5 indexing and extraction behavior is unchanged.

## Impact

- **Modified files**: `Pages/Index.cshtml`, `Pages/Index.cshtml.cs`, `Controllers/DocumentsController.cs`, `Data/DocumentRepository.cs`
- **New files**: `Pages/Search.cshtml`, `Pages/Search.cshtml.cs`
- **No schema migrations needed**: FTS5 virtual table already exists; only query behavior changes.
- **No breaking changes** to existing `GET /api/documents/search` — pagination params are optional and default to existing behavior (`limit=20`, `offset=0`).
