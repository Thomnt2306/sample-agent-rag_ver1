## ADDED Requirements

### Requirement: Structured metadata extraction endpoint
The system SHALL provide a `POST /extract-structured` endpoint that accepts a PDF or image file and returns parsed metadata fields specific to Vietnamese administrative documents (văn bản hành chính).

#### Scenario: Extract fields from a standard administrative document
- **WHEN** a client sends a `POST /extract-structured` request with a Vietnamese administrative document PDF or image
- **THEN** the system SHALL first run full-text OCR, then apply regex-based parsing, and return a JSON response containing: `raw_text` (full OCR text), `confidence` (overall OCR confidence), `metadata` (object with administrative fields), and `extraction_quality` (object with `fields_found` count and `fields_total` count)

#### Scenario: Metadata object structure
- **WHEN** the system returns a successful structured extraction response
- **THEN** the `metadata` object SHALL contain the following fields (each may be `null` if not found): `so_van_ban` (document number/identifier, e.g. "123/NQ-CP"), `ngay_ky` (signing date as ISO string or raw string), `co_quan_ban_hanh` (issuing authority), `nguoi_ky` (signatory name), `trich_yeu` (document summary/title), `loai_van_ban` (document type, e.g. "Nghị quyết", "Quyết định", "Thông tư")

#### Scenario: Partial extraction when some fields are missing
- **WHEN** the OCR text does not contain recognizable patterns for some metadata fields
- **THEN** the system SHALL return `null` for those fields, populate whatever fields CAN be extracted, and still return HTTP 200 (not an error)

#### Scenario: Reject unsupported file type
- **WHEN** a client uploads a file with an unsupported extension
- **THEN** the system SHALL return HTTP 422 with a descriptive error message

### Requirement: Document type detection
The system SHALL detect and populate `loai_van_ban` by matching known Vietnamese administrative document type keywords in the extracted text.

#### Scenario: Detect Nghị quyết
- **WHEN** the OCR text contains "NGHỊ QUYẾT" or "Nghị quyết"
- **THEN** `loai_van_ban` SHALL be set to `"Nghị quyết"`

#### Scenario: Detect other known types
- **WHEN** the OCR text contains keywords for Quyết định, Thông tư, Công văn, Chỉ thị, Thông báo
- **THEN** `loai_van_ban` SHALL be set to the corresponding normalized Vietnamese document type name

#### Scenario: Unknown document type
- **WHEN** no known document type keyword is found in the text
- **THEN** `loai_van_ban` SHALL be `null`
