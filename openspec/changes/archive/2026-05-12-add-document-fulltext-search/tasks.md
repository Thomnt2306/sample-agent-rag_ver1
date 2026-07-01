## 1. Repository Layer

- [x] 1.1 Update `DocumentRepository.SearchDocuments` signature to accept `int limit`, `int offset` parameters (default 20 / 0) and return `(List<SearchResult> Items, int Total)` instead of `List<DocumentRecord>`
- [x] 1.2 Define `SearchResult` record in `DocumentRepository.cs` with fields: `DocumentRecord Doc` and `string? Snippet`
- [x] 1.3 Rewrite the FTS5 query to use `snippet(documents_fts, 0, '', '', '…', 10)` for snippet generation and a `COUNT(*)` subquery (or two-pass query) to return total count alongside results
- [x] 1.4 Add `try/catch` for `Microsoft.Data.Sqlite.SqliteException` in `SearchDocuments` and rethrow as a domain exception (e.g., `InvalidSearchQueryException`) to allow the controller to return `400`

## 2. API Enhancements

- [x] 2.1 Update `DocumentsController.Search` to accept `[FromQuery] int limit = 20` and `[FromQuery] int offset = 0` parameters; clamp `limit` to max 100
- [x] 2.2 Update the `Search` action to call the updated `SearchDocuments(q, limit, offset)` and return `{ results, total, limit, offset }` where each result includes `snippet`
- [x] 2.3 Catch `InvalidSearchQueryException` (or `SqliteException`) in `Search` and return `400 Bad Request` with `{ "error": "invalid_query" }`

## 3. Search Razor Page

- [x] 3.1 Create `Pages/Search.cshtml.cs` (`SearchModel`) with `[BindProperty(SupportsGet = true)] string? Q`, `List<SearchResult> Results`, `int Total`, `int Limit = 20`, `int Offset` properties
- [x] 3.2 Implement `SearchModel.OnGet()`: skip search when `Q` is blank; call `_repo.SearchDocuments(Q, Limit, Offset)` when non-blank; populate `Results` and `Total`
- [x] 3.3 Create `Pages/Search.cshtml`: display "Enter a term to search documents" when `Q` is blank; display result count header ("Found N results for 'Q'"); display "No documents found" when results are empty; render result table with filename link, type, status badge, confidence, and snippet
- [x] 3.4 Add Previous/Next pagination links to `Search.cshtml` using `offset` arithmetic
- [x] 3.5 Add "← Back to Documents" link to `Search.cshtml`

## 4. Index Page Search Bar

- [x] 4.1 Add a `<form method="get" action="/search">` search bar (text input + submit button) to `Pages/Index.cshtml`, above the upload card or between the upload card and the document table
- [x] 4.2 Add HTML5 `required` attribute and `minlength="1"` to the search input for client-side empty-query validation

## 5. Verification

- [x] 5.1 Run `dotnet build` and confirm zero errors
- [x] 5.2 Start the app (`dotnet run`) and manually verify: search bar appears on `/`, submitting navigates to `/search?q=...`, results display with snippets, pagination links appear when >20 results
- [x] 5.3 Verify `GET /api/documents/search?q=test&limit=5&offset=0` returns `total`, `limit`, `offset`, and `snippet` in each result item
- [x] 5.4 Verify `GET /api/documents/search?q="unclosed` returns HTTP 400 with `{ "error": "invalid_query" }`
- [x] 5.5 Verify `GET /api/documents/search` (no `q`) returns HTTP 400 with `{ "error": "query_required" }`
