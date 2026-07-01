## MODIFIED Requirements

### Requirement: Search endpoint accepts multi-filter parameters
The `GET /api/documents/search` endpoint SHALL accept the following additional optional query parameters alongside existing `q`, `limit`, `offset`: `doc_type` (code string), `issuing_org`, `retention_period`, `issued_from`, `issued_to`, `status`, `search_mode`. See `document-search-advanced` spec for full filter behavior.

#### Scenario: Existing q parameter still works
- **WHEN** a request is made with only `?q=keyword` (no new filters)
- **THEN** the existing keyword search behavior is preserved exactly

#### Scenario: New filters are all optional
- **WHEN** none of the new filter parameters are provided
- **THEN** the search behavior is identical to the previous implementation

### Requirement: Search response includes extended document fields
The search response `results` array SHALL include all 7 TT02/2019 metadata fields plus `doc_type` (code) and `doc_type_name` (display name from JOIN) per result item, in addition to the existing fields.

#### Scenario: Response format extended
- **WHEN** a search returns a document
- **THEN** the result item SHALL include `subject`, `issuing_org`, `issued_date`, `document_code`, `dossier_code`, `doc_number`, `retention_period`, `doc_type` (code string), and `doc_type_name` (or null)

### Requirement: FTS5 virtual table indexes additional fields
The `documents_fts` FTS5 virtual table SHALL be rebuilt to include `subject`, `issuing_org`, and `summarized_text` columns, with `tokenize='unicode61 remove_diacritics 0'` to preserve Vietnamese diacritics.

#### Scenario: Vietnamese text with diacritics is indexed correctly
- **WHEN** `subject = 'Nghị quyết về quy hoạch'` is indexed
- **THEN** FTS5 MATCH `'quy hoạch'` (with diacritics) SHALL return that document

#### Scenario: summarized_text is searchable
- **WHEN** a document has `summarized_text` containing "chính sách thuế"
- **THEN** FTS5 MATCH `'chính sách thuế'` SHALL include that document in results

#### Scenario: Rebuild on deployment
- **WHEN** the migration that adds columns to FTS5 runs
- **THEN** existing document data SHALL be re-indexed into the new FTS5 structure via a `'rebuild'` insert
