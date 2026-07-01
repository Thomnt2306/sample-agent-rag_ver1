## ADDED Requirements

### Requirement: Multi-filter search endpoint
The system SHALL provide `GET /api/documents/search` accepting optional filter parameters in addition to keyword `q`: `doc_type` (code string, exact match), `issuing_org` (string, partial match), `retention_period` (enum string), `issued_from` (ISO date), `issued_to` (ISO date), `status` (string). All filters are optional and combinable.

#### Scenario: Filter by document type code
- **WHEN** a request includes `?doc_type=nghi_quyet`
- **THEN** the response SHALL only include documents where `doc_type = 'nghi_quyet'` (exact match on code)

#### Scenario: Filter by date range
- **WHEN** a request includes `?issued_from=2025-01-01&issued_to=2025-12-31`
- **THEN** the response SHALL only include documents where `issued_date` is within the range (inclusive)

#### Scenario: Filter by retention period
- **WHEN** a request includes `?retention_period=permanent`
- **THEN** the response SHALL only include documents with `retention_period = 'permanent'`

#### Scenario: Partial match on issuing_org
- **WHEN** a request includes `?issuing_org=Bộ Nội vụ`
- **THEN** the response SHALL include documents where `issuing_org` LIKE `%Bộ Nội vụ%` (case-insensitive)

#### Scenario: Filters combined with keyword
- **WHEN** a request includes `?q=quy định&doc_type=quyet_dinh&issued_from=2025-01-01`
- **THEN** the response SHALL only return documents matching ALL conditions simultaneously

### Requirement: Keyword search covers metadata fields
The system SHALL search keyword `q` across: `subject` (FTS5), `issuing_org` (FTS5), `extracted_text` (FTS5), `summarized_text` (FTS5), `dossier_code` (LIKE), `document_code` (LIKE), `doc_number` (LIKE). Results from all fields are unioned before applying filters.

#### Scenario: Keyword matches subject
- **WHEN** `q=chính sách thuế` and a document has `subject` containing "chính sách thuế"
- **THEN** that document SHALL appear in results

#### Scenario: Keyword matches summarized_text
- **WHEN** `q=tóm tắt` and a document has `summarized_text` containing that phrase
- **THEN** that document SHALL appear in results (FTS5 match on `summarized_text`)

#### Scenario: Keyword matches document code
- **WHEN** `q=H41.05.0001` and a document has `dossier_code = 'H41.05.0001'`
- **THEN** that document SHALL appear in results

#### Scenario: Keyword matches doc_number
- **WHEN** `q=05/2025/TT-BNV` and a document has `doc_number = '05/2025/TT-BNV'`
- **THEN** that document SHALL appear in results

### Requirement: Response includes doc_type and metadata fields
The search response SHALL include `doc_type` (code string), `doc_type_name` (display name from JOIN), and all 7 TT02/2019 metadata fields in each result item.

#### Scenario: doc_type populated from join
- **WHEN** a document has `doc_type` set to a valid code
- **THEN** the response item SHALL include `"doc_type": "nghi_quyet"` and `"doc_type_name": "Nghị quyết"`

#### Scenario: doc_type null when not set
- **WHEN** a document has `doc_type = null` (not set)
- **THEN** the response item SHALL include `"doc_type": null` and `"doc_type_name": null`

### Requirement: FTS5 extended with subject, issuing_org, and summarized_text
The system SHALL update the `documents_fts` virtual table to index `subject`, `issuing_org`, and `summarized_text` in addition to `extracted_text`. The tokenizer SHALL use `unicode61 remove_diacritics 0` to preserve Vietnamese diacritics.

#### Scenario: FTS5 indexes subject
- **WHEN** a document has `subject = 'Nghị quyết về quy hoạch'` and is inserted
- **THEN** FTS5 MATCH for `"quy hoạch"` SHALL return that document

#### Scenario: FTS5 indexes summarized_text
- **WHEN** a document has `summarized_text = 'Quy định về phí bảo vệ môi trường'` and is inserted
- **THEN** FTS5 MATCH for `"phí bảo vệ"` SHALL return that document

#### Scenario: Triggers keep FTS in sync
- **WHEN** a document's `subject`, `issuing_org`, or `summarized_text` is updated via PATCH
- **THEN** the FTS5 index SHALL be updated atomically via database triggers

### Requirement: SQL indexes for performance
The system SHALL create SQL indexes on: `documents(doc_type)`, `documents(issued_date)`, `documents(issuing_org)`, `documents(retention_period)`, `documents(dossier_code)`.

#### Scenario: Index created in migration
- **WHEN** the migration runs
- **THEN** all 5 indexes SHALL be present in the SQLite schema

### Requirement: search_mode parameter
The system SHALL accept `search_mode` parameter with values `keyword` (default) or `semantic`. When `semantic` is requested but not yet implemented, the system SHALL fall back to `keyword` and include `"search_mode_used": "keyword"` in the response.

#### Scenario: Default mode is keyword
- **WHEN** a request omits `search_mode`
- **THEN** the system SHALL use keyword mode and return `"search_mode": "keyword"` in response

#### Scenario: Semantic fallback
- **WHEN** `search_mode=semantic` but semantic search is not configured
- **THEN** the system SHALL return results using keyword mode with `"search_mode_used": "keyword", "warning": "semantic_not_configured"` in response
