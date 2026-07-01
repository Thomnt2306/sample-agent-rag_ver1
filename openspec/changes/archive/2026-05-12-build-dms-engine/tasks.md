## 1. Project Scaffold

- [x] 1.1 Create `src/dms-engine/` directory and scaffold ASP.NET Core project: `dotnet new web -n DmsEngine -o src/dms-engine/`
- [x] 1.2 Create directory structure inside project: `Api/`, `Data/`, `Services/`, `Pages/`, `wwwroot/`
- [x] 1.3 Add NuGet packages: `Microsoft.Data.Sqlite`, `Serilog.AspNetCore` (optional logging)
- [x] 1.4 Create `src/dms-engine/AppConfig.cs` — typed config class bound from environment variables (`PORT`, `OCR_ENGINE_URL`, `DATA_DIR`, `DB_PATH`, `UPLOAD_DIR`) with defaults via `IConfiguration`
- [x] 1.5 Create `.env.example` documenting all environment variables
- [x] 1.6 Add `.gitignore` entries for `bin/`, `obj/`, `*.user`, `*.sqlite`, upload files

## 2. Database Layer

- [x] 2.1 Create `src/dms-engine/Data/schema.sql` — `documents` table DDL and FTS5 virtual table definition
- [x] 2.2 Create `src/dms-engine/Data/triggers.sql` — FTS5 sync triggers for INSERT, UPDATE (on `extracted_text`), DELETE
- [x] 2.3 Create `src/dms-engine/Data/DbInitializer.cs` — open `Microsoft.Data.Sqlite` connection, run schema + triggers SQL on startup, register as singleton via DI
- [x] 2.4 Create `src/dms-engine/Data/DocumentRepository.cs` — repository class with methods: `InsertDocument`, `GetById`, `ListDocuments`, `UpdateDocument`, `DeleteDocument`, `SearchDocuments` (FTS5 query)

## 3. File Storage

- [x] 3.1 Create `src/dms-engine/Services/StorageService.cs` — ensure `UPLOAD_DIR` exists on startup; `SaveFileAsync(IFormFile file, string documentId)` returns `(filePath, filename)`; path traversal prevention using `Path.GetFileName()` only; registered as scoped service via DI
- [x] 3.2 Create `data/dms/uploads/.gitkeep` to ensure the uploads directory is tracked in git

## 4. OCR Integration Service

- [x] 4.1 Create `src/dms-engine/Services/OcrService.cs` — `ProcessAsync(string documentId)` method: sets status to `processing`, sends `IFormFile` via `IHttpClientFactory` HTTP POST to `${OCR_ENGINE_URL}/extract`, applies confidence thresholds, updates document record; handles `HttpRequestException` and non-2xx responses by setting `status: "failed"` and storing error in `metadata.ocr_error`
- [x] 4.2 Register named `HttpClient` ("ocr-engine") in `Program.cs` with `BaseAddress` from `AppConfig.OCR_ENGINE_URL`
- [x] 4.3 Implement confidence threshold logic in `OcrService.cs`: `≥0.85 → completed`, `0.70–0.84 → needs_review`, `<0.70 → failed`

## 5. REST API Endpoints

- [x] 5.1 Create `src/dms-engine/Api/DocumentsApi.cs` — static class with extension method `MapDocumentsApi(this WebApplication app)` registering all Minimal API endpoints
- [x] 5.2 Implement `POST /api/documents` — accept `IFormFile`, validate MIME type, call `StorageService.SaveFileAsync`, insert DB record, fire `_ = Task.Run(() => ocrService.ProcessAsync(id))`, return `Results.Created`
- [x] 5.3 Implement `GET /api/documents` — list with query params `status`, `doc_type`, `limit` (default 20), `offset` (default 0)
- [x] 5.4 Implement `GET /api/documents/search` — validate `q` param, call `DocumentRepository.SearchDocuments`, return results (register before `GET /api/documents/{id}` to avoid route conflict)
- [x] 5.5 Implement `GET /api/documents/{id}` — return document or `Results.NotFound()`
- [x] 5.6 Implement `PATCH /api/documents/{id}` — accept JSON body, partial update; handle `trigger_ocr: true` special field
- [x] 5.7 Implement `DELETE /api/documents/{id}` — delete DB record and file from disk, return `Results.NoContent()`
- [x] 5.8 Implement `GET /api/documents/{id}/file` — resolve file path from DB record only, return `Results.File(stream, contentType)`
- [x] 5.9 Implement `GET /health` returning `Results.Ok(new { status = "ok" })`

## 6. ASP.NET Core App Wiring

- [x] 6.1 Configure `src/dms-engine/Program.cs` — register services (`DbInitializer`, `DocumentRepository`, `StorageService`, `OcrService`, named `HttpClient`), configure Razor Pages, static files, Minimal API endpoints, 404 handler
- [x] 6.2 Add startup logic in `Program.cs` — call `DbInitializer.Initialize()` and `StorageService.EnsureUploadDir()` before `app.Run()`
- [x] 6.3 Configure `appsettings.json` and `appsettings.Development.json` with default values; environment variables override via `IConfiguration`

## 7. Web GUI — Razor Pages

- [x] 7.1 Create `src/dms-engine/Pages/Shared/_Layout.cshtml` — base Razor layout with navigation header and CSS imports
- [x] 7.2 Create `src/dms-engine/wwwroot/css/site.css` — CSS Grid two-column split-pane layout; status badge color classes (`status-completed`, `status-needs_review`, `status-failed`, `status-processing`, `status-pending`)
- [x] 7.3 Create `src/dms-engine/Pages/Index.cshtml` + `Index.cshtml.cs` — document list page: table with filename, doc_type, status badge, confidence, date; upload form (`enctype="multipart/form-data"`, file + doc_type); empty state message
- [x] 7.4 Create `src/dms-engine/Pages/View.cshtml` + `View.cshtml.cs` — split-pane viewer: left pane with conditional PDF.js embed (`<iframe>` pointing to `/api/documents/{id}/file`) or `<img>` for images; right pane with metadata table, entities display, extracted text `<pre>` block; auto-refresh `<meta http-equiv="refresh">` for pending/processing status
- [x] 7.5 Handle 404 in `View.cshtml.cs` `OnGet` — if document not found, return `NotFound()`

## 8. Docker Packaging

- [x] 8.1 Create `src/dms-engine/Dockerfile` — multi-stage build: `sdk:9.0` build stage runs `dotnet restore` then `dotnet publish -c Release -o /app/publish`; production stage uses `aspnet:9.0-alpine`, copies `/app/publish`, exposes port 8080 (ASP.NET Core default in containers), sets `ASPNETCORE_URLS=http://+:8080`
- [x] 8.2 Create `src/dms-engine/.dockerignore` — exclude `bin/`, `obj/`, `.env`, `*.sqlite`, upload files
- [x] 8.3 Update `docker-compose.yml` — add `dms-engine` service: build context `./src/dms-engine`, port `3000:8080`, volume `./data/dms:/app/data/dms`, env vars `OCR_ENGINE_URL=http://ocr-engine:8000`, `depends_on: [ocr-engine]`

## 9. Verification

- [ ] 9.1 Test `docker compose up dms-engine` — confirm service starts, `GET /health` returns 200
- [ ] 9.2 Test file upload via GUI — upload a PDF, verify status changes from `pending → processing → completed/needs_review/failed`
- [ ] 9.3 Test split-pane viewer — open `/view/:id` for a PDF and an image, verify both panes render correctly
- [ ] 9.4 Test search — upload a document with known text content, search for a term, verify it appears in results
- [ ] 9.5 Test delete — delete a document, verify file is removed from disk and document no longer appears in list
- [ ] 9.6 Test OCR engine unavailable — stop `ocr-engine`, upload a document, verify status becomes `failed` with `metadata.ocr_error` set
