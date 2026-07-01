## ADDED Requirements

### Requirement: TT02/2019 metadata fields on document entity
The system SHALL add the following nullable columns to the `documents` table via an additive EF Core migration: `dossier_code` (TEXT), `document_code` (TEXT UNIQUE nullable), `doc_number` (TEXT), `issued_date` (TEXT, ISO date "YYYY-MM-DD"), `issuing_org` (TEXT), `subject` (TEXT), `retention_period` (TEXT enum: "10y"|"20y"|"50y"|"permanent"). The existing `doc_type` column (TEXT) is retained as the FK field — it stores the `code` value of `document_types` (e.g., `"nghi_quyet"`). No separate `doc_type_id` UUID column is added.

#### Scenario: Migration is additive — existing data preserved
- **WHEN** the EF Core migration runs on a database with existing documents
- **THEN** all existing document records SHALL be preserved with NULL values in the new columns

#### Scenario: document_code unique constraint
- **WHEN** two documents are saved with the same non-null `document_code`
- **THEN** the system SHALL reject the second insert/update with a unique constraint violation

### Requirement: retention_period validation
The system SHALL validate that `retention_period`, when provided, is one of: `"10y"`, `"20y"`, `"50y"`, `"permanent"`. Any other value SHALL be rejected.

#### Scenario: Valid retention period accepted
- **WHEN** a PATCH request sets `retention_period` to `"permanent"`
- **THEN** the document SHALL be updated successfully

#### Scenario: Invalid retention period rejected
- **WHEN** a PATCH request sets `retention_period` to `"100y"` or any non-enum value
- **THEN** the system SHALL return 400 Bad Request with `{ "error": "invalid_retention_period" }`

### Requirement: doc_type code validation
The system SHALL validate that `doc_type`, when provided in a PATCH or POST request, references an existing active (`is_active=1`) document type by `code`.

#### Scenario: Valid doc_type code accepted
- **WHEN** a PATCH request sets `doc_type` to `"nghi_quyet"` and that code exists and is active
- **THEN** the document SHALL be updated successfully

#### Scenario: Inactive or non-existent doc_type code rejected
- **WHEN** a PATCH request sets `doc_type` to a code that is inactive or does not exist in `document_types`
- **THEN** the system SHALL return 400 Bad Request with `{ "error": "invalid_doc_type_code" }`

### Requirement: Metadata edit form on View page
The system SHALL display a "Thông tin lưu trữ" section on `/view/{id}` allowing `DocumentManager` and `SystemAdmin` to edit TT02/2019 fields.

#### Scenario: All metadata fields are editable
- **WHEN** an authorized user opens `/view/{id}` and clicks the Edit button in "Thông tin lưu trữ" section
- **THEN** the section SHALL show editable inputs for: `dossier_code`, `document_code`, `doc_number`, `issued_date` (date picker), `issuing_org`, `subject`, `retention_period` (dropdown), `doc_type` (dropdown loaded from `/api/document-types/active`, public endpoint)

#### Scenario: Viewer role cannot edit metadata
- **WHEN** a `Viewer` role user opens `/view/{id}`
- **THEN** the "Thông tin lưu trữ" section SHALL display read-only values without an Edit button

#### Scenario: Metadata saved via PATCH API
- **WHEN** an authorized user saves the metadata form
- **THEN** the frontend SHALL send `PATCH /api/documents/{id}` with only the changed fields and display a success notification

### Requirement: PATCH endpoint accepts TT02/2019 fields
The system SHALL update `DocumentsController.Patch` to accept and persist the new metadata fields in addition to existing fields.

#### Scenario: Partial update of metadata fields
- **WHEN** a PATCH request includes only `{ "subject": "Quy định về...", "issued_date": "2025-03-15" }`
- **THEN** only those two fields SHALL be updated; all other fields remain unchanged
