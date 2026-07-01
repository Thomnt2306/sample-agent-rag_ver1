# dms-search Specification

## Purpose
TBD - created by archiving change build-dms-engine. Update Purpose after archive.
## Requirements
### Requirement: Full-text search over extracted text
The system SHALL provide `GET /api/documents/search?q=<query>` that performs full-text search across the `extracted_text` field of all documents using SQLite FTS5. Results SHALL be ranked by relevance.

#### Scenario: Search returns matching documents
- **WHEN** a client sends `GET /api/documents/search?q=invoice`
- **THEN** the system returns HTTP 200 with an array of documents whose `extracted_text` contains the term, ordered by FTS5 relevance rank

#### Scenario: Search with no matches returns empty array
- **WHEN** a client sends `GET /api/documents/search?q=xyznonexistent`
- **THEN** the system returns HTTP 200 with `{"results": [], "total": 0}`

#### Scenario: Empty query string rejected
- **WHEN** a client sends `GET /api/documents/search` with no `q` param or an empty string
- **THEN** the system returns HTTP 400 with `{"error": "query_required"}`

---

### Requirement: FTS index kept in sync automatically
The system SHALL use SQLite FTS5 triggers to keep the search index synchronized with the `documents` table. The index SHALL be updated on INSERT, UPDATE, and DELETE of `extracted_text`.

#### Scenario: Index updated after OCR completion
- **WHEN** a document's `extracted_text` is updated after OCR processing
- **THEN** a subsequent search for terms in that text returns the document

#### Scenario: Index updated after document deletion
- **WHEN** a document is deleted via `DELETE /api/documents/:id`
- **THEN** the document no longer appears in search results

