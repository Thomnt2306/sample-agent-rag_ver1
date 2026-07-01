## MODIFIED Requirements

### Requirement: Keyword search covers six document text fields
The system SHALL, when `q` is provided, search across all of: `subject` (trích yếu), `doc_number` (số ký hiệu), `extracted_text`, `summarized_text`, `document_code` (mã tài liệu), and `dossier_code` (mã hồ sơ) using LIKE partial matching. The FTS5 virtual table and triggers SHALL NOT be used.

#### Scenario: Keyword matches subject field
- **WHEN** `GET /api/documents/search?q=quyết định` is requested
- **THEN** documents whose `subject` contains "quyết định" are returned

#### Scenario: Keyword matches document_code field
- **WHEN** `GET /api/documents/search?q=QD-2024` is requested
- **THEN** documents whose `document_code` contains "QD-2024" are returned

#### Scenario: Keyword matches extracted_text field
- **WHEN** `GET /api/documents/search?q=hợp đồng` is requested
- **THEN** documents whose `extracted_text` contains "hợp đồng" are returned

#### Scenario: Keyword matches summarized_text field
- **WHEN** `GET /api/documents/search?q=tóm tắt` is requested
- **THEN** documents whose `summarized_text` contains "tóm tắt" are returned

### Requirement: search_mode parameter is removed
The `search_mode` query parameter SHALL no longer be accepted. The response SHALL NOT include `search_mode_used` or `warning` fields.

#### Scenario: Request without search_mode succeeds
- **WHEN** `GET /api/documents/search?q=test` is requested (no search_mode)
- **THEN** the response returns `results`, `total`, `limit`, `offset` and does NOT include `search_mode_used` or `warning`

#### Scenario: Request with legacy search_mode is accepted silently
- **WHEN** `GET /api/documents/search?q=test&search_mode=keyword` is requested
- **THEN** the parameter is ignored and results are returned normally (no error)

## REMOVED Requirements

### Requirement: FTS5 full-text search
**Reason**: FTS5 adds maintenance complexity and trigger overhead. LIKE-based search is sufficient at current data scale and simpler to maintain.
**Migration**: No migration needed for callers. The `q` parameter continues to work with LIKE matching. Remove `search_mode=keyword` from any stored queries.
