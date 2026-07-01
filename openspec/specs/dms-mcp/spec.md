# dms-mcp Specification

## Purpose
MCP server that exposes DMS Engine functionality as MCP tools, prompts, and resources for AI agents. Supports stdio transport for local/VS Code use and Streamable-HTTP transport at port 8011 for Docker deployment.

## Requirements

### Requirement: Provide MCP server with document tools
The system SHALL provide a FastMCP server at `src/dms-mcp/` that exposes DMS Engine functionality as MCP tools. The server SHALL support both `stdio` transport (for local dev and VS Code) and `Streamable-HTTP` transport at `http://dms-mcp:8011/mcp` (for Docker deployment). All tools SHALL communicate with DMS Engine via HTTP using the `DMS_ENGINE_URL` environment variable (default `http://dms-engine:8080`).

#### Scenario: Server starts with stdio transport
- **WHEN** the server is launched without HTTP flag
- **THEN** it listens on stdin/stdout using MCP stdio protocol

#### Scenario: Server starts with HTTP transport
- **WHEN** the server is launched with `--transport streamable-http` or via Docker
- **THEN** it listens at `http://0.0.0.0:8011/mcp` using Streamable-HTTP transport

#### Scenario: DMS Engine unreachable
- **WHEN** a tool is called and DMS Engine is not reachable
- **THEN** the tool returns `isError: true` with a human-readable message describing the connection failure

---

### Requirement: list_pending_documents tool
The system SHALL expose a `list_pending_documents` MCP tool that returns paginated documents with `status=needs_review` from DMS Engine. The tool is read-only (`readOnly=true`, `destructive=false`).

#### Scenario: List with default parameters
- **WHEN** `list_pending_documents` is called with no arguments
- **THEN** it returns up to 20 documents with `status=needs_review`, sorted by `created_at` ascending

#### Scenario: List with limit and offset
- **WHEN** `list_pending_documents` is called with `limit=5, offset=10`
- **THEN** it returns at most 5 documents starting from the 11th pending document

#### Scenario: Filter by doc_type
- **WHEN** `list_pending_documents` is called with `doc_type="nghi_quyet"`
- **THEN** it returns only documents with `doc_type=nghi_quyet` and `status=needs_review`

#### Scenario: No pending documents
- **WHEN** there are no documents with `status=needs_review`
- **THEN** the tool returns `{ items: [], total: 0, offset: 0 }`

---

### Requirement: get_document_for_review tool
The system SHALL expose a `get_document_for_review` MCP tool that returns full document details including `extracted_text` and a computed `text_quality_hint` object. The tool is read-only (`readOnly=true`, `destructive=false`).

#### Scenario: Get existing document
- **WHEN** `get_document_for_review` is called with a valid `document_id`
- **THEN** it returns the document with all fields including `extracted_text` (untruncated) and `text_quality_hint`

#### Scenario: text_quality_hint computed correctly — good quality
- **WHEN** the document's `extracted_text` has `diacritic_ratio >= 0.20`
- **THEN** `text_quality_hint.quality_level = "good"` and `correction_recommended = false`

#### Scenario: text_quality_hint computed correctly — degraded quality
- **WHEN** the document's `extracted_text` has `0.08 <= diacritic_ratio < 0.20`
- **THEN** `text_quality_hint.quality_level = "degraded"` and `correction_recommended = true`

#### Scenario: text_quality_hint computed correctly — poor quality
- **WHEN** the document's `extracted_text` has `diacritic_ratio < 0.08`
- **THEN** `text_quality_hint.quality_level = "poor"` and `correction_recommended = true`

#### Scenario: Document not found
- **WHEN** `get_document_for_review` is called with a non-existent `document_id`
- **THEN** the tool returns `isError: true` with message indicating document not found

---

### Requirement: update_document_text tool
The system SHALL expose an `update_document_text` MCP tool that sends a PATCH request to DMS Engine to update `extracted_text` with corrected Vietnamese text. The tool is idempotent (`destructive=false`, `idempotent=true`).

#### Scenario: Update text successfully
- **WHEN** `update_document_text` is called with a valid `document_id` and `corrected_text`
- **THEN** it returns `{ id, status: "updated", text_length_before, text_length_after }`

#### Scenario: Update with correction_note
- **WHEN** `update_document_text` is called with a `correction_note`
- **THEN** the note is stored in the document's `metadata.correction_note` field

---

### Requirement: update_document_metadata tool
The system SHALL expose an `update_document_metadata` MCP tool that sends a PATCH request to DMS Engine to update `doc_type` and `entities` (structured metadata). The tool is idempotent.

#### Scenario: Update metadata successfully
- **WHEN** `update_document_metadata` is called with valid `document_id` and `entities`
- **THEN** it returns `{ id, status: "updated", updated_at }`

#### Scenario: Partial entities update
- **WHEN** only some fields in `entities` are provided (others null)
- **THEN** only the non-null fields are updated; existing fields are preserved

---

### Requirement: update_document_summary tool
The system SHALL expose an `update_document_summary` MCP tool that sends a PATCH request to `PATCH /api/documents/{id}/summary` on DMS Engine to save an AI-generated summary. The tool is idempotent.

#### Scenario: Save summary successfully
- **WHEN** `update_document_summary` is called with a valid `document_id` and non-empty `summary_text`
- **THEN** it returns `{ id, status: "updated", summary_length }`

#### Scenario: Empty summary rejected
- **WHEN** `update_document_summary` is called with an empty `summary_text`
- **THEN** the tool returns `isError: true` with message requiring non-empty text

---

### Requirement: approve_document tool
The system SHALL expose an `approve_document` MCP tool that transitions a document's status from `needs_review` to `completed` via PATCH to DMS Engine. The tool is idempotent.

#### Scenario: Approve document successfully
- **WHEN** `approve_document` is called with a valid `document_id`
- **THEN** it returns `{ id, status: "completed", approved_at }`

#### Scenario: Approve already completed document
- **WHEN** `approve_document` is called on a document already `completed`
- **THEN** it returns success (idempotent — no error)

---

### Requirement: reject_document tool
The system SHALL expose a `reject_document` MCP tool that transitions a document's status to `failed` with a mandatory reason. The tool is idempotent.

#### Scenario: Reject document with reason
- **WHEN** `reject_document` is called with `document_id` and a non-empty `reason`
- **THEN** it returns `{ id, status: "failed", reason }`

#### Scenario: Reject without reason rejected
- **WHEN** `reject_document` is called with an empty `reason`
- **THEN** the tool returns `isError: true` with message requiring a reason

---

### Requirement: get_document_statistics tool
The system SHALL expose a `get_document_statistics` MCP tool that returns aggregate counts of documents grouped by status. The tool is read-only.

#### Scenario: Return statistics
- **WHEN** `get_document_statistics` is called
- **THEN** it returns `{ total, by_status: { pending, processing, needs_review, completed, failed }, last_updated }`

---

### Requirement: search_documents tool
The system SHALL expose a `search_documents` MCP tool that performs full-text search over documents with `status=completed` via DMS Engine search API. The tool is read-only.

#### Scenario: Search with keyword
- **WHEN** `search_documents` is called with a non-empty `query`
- **THEN** it returns `{ results: [{ id, filename, doc_type, snippet, created_at }], total }`

#### Scenario: Search returns only completed documents
- **WHEN** documents exist with both `needs_review` and `completed` status
- **THEN** search results only include `completed` documents

---

### Requirement: Provide MCP prompts for agent reasoning
The system SHALL expose four MCP prompts: `review_assistant_system`, `correct_vietnamese_text`, `extract_document_metadata`, and `summarize_document_content`. Prompts SHALL be available via MCP `prompts/get` protocol call.

#### Scenario: review_assistant_system prompt returned
- **WHEN** a client calls `prompts/get` with name `review_assistant_system`
- **THEN** the server returns the system prompt text with agent task description and rules

#### Scenario: correct_vietnamese_text prompt with arguments
- **WHEN** a client calls `prompts/get` with name `correct_vietnamese_text` and arguments `raw_text` and `filename`
- **THEN** the server returns the prompt with `{raw_text}` and `{filename}` substituted

#### Scenario: extract_document_metadata prompt with argument
- **WHEN** a client calls `prompts/get` with name `extract_document_metadata` and argument `corrected_text`
- **THEN** the server returns the prompt with `{corrected_text}` substituted

#### Scenario: summarize_document_content prompt with arguments
- **WHEN** a client calls `prompts/get` with name `summarize_document_content` and arguments `corrected_text` and `doc_type`
- **THEN** the server returns a Vietnamese-language prompt instructing the LLM to produce a 3–5 sentence summary

---

### Requirement: Provide MCP resources for document data
The system SHALL expose four MCP resources: `dms://queue/needs_review`, `dms://document/{id}`, `dms://statistics`, and `dms://config/quality_thresholds`. Resources SHALL be read-only and accessible via MCP `resources/read` protocol call.

#### Scenario: Read needs_review queue resource
- **WHEN** a client reads `dms://queue/needs_review`
- **THEN** the server returns a summary list of pending documents (id, filename, created_at, text_quality_hint.quality_level)

#### Scenario: Read document resource by ID
- **WHEN** a client reads `dms://document/{id}` with a valid document ID
- **THEN** the server returns the full document details matching `get_document_for_review` output

#### Scenario: Read statistics resource
- **WHEN** a client reads `dms://statistics`
- **THEN** the server returns aggregate document counts by status

#### Scenario: Read quality thresholds config resource
- **WHEN** a client reads `dms://config/quality_thresholds`
- **THEN** the server returns `{ good: 0.20, degraded: 0.08, poor: 0.0 }` thresholds as JSON
