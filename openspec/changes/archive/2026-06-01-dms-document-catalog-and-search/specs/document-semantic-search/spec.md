## ADDED Requirements

### Requirement: Document embedding table
The system SHALL provide a `document_embeddings` table: `document_id` (TEXT PK FK → documents.id), `embedding` (BLOB float32 array), `model_name` (TEXT), `indexed_at` (TEXT ISO-8601).

#### Scenario: Table created in migration
- **WHEN** the Phase D migration runs
- **THEN** the `document_embeddings` table SHALL exist with correct schema

### Requirement: Embedding generation on document update
The system (OCR service or a dedicated embedding service in Python) SHALL generate embeddings for the concatenated `subject + " " + issuing_org` fields whenever a document is saved or these fields are updated.

#### Scenario: Embedding created after metadata update
- **WHEN** `subject` or `issuing_org` is updated via PATCH
- **THEN** the embedding service SHALL generate and store a new embedding within a reasonable time (async, eventual consistency acceptable)

#### Scenario: Embedding not generated for documents with empty subject and issuing_org
- **WHEN** both `subject` and `issuing_org` are null/empty
- **THEN** no embedding SHALL be stored (skip silently)

### Requirement: Semantic search via API
The system SHALL support `search_mode=semantic` in `GET /api/documents/search`. When enabled, the API SHALL call the Python embedding service to generate a query vector, compute cosine similarity against `document_embeddings`, return top-K results, and then apply SQL filters.

#### Scenario: Semantic search returns relevant results
- **WHEN** query is "văn bản về chính sách thuế nội địa" and documents contain "quy định thu ngân sách nhà nước"
- **THEN** the semantic search SHALL rank the relevant document higher than a keyword search would

#### Scenario: Semantic score in response
- **WHEN** `search_mode=semantic` is used
- **THEN** each result item SHALL include `"semantic_score": <float 0-1>`

#### Scenario: SQL filters still applied in semantic mode
- **WHEN** `search_mode=semantic&doc_type=nghi_quyet`
- **THEN** semantic similarity results SHALL be filtered by `doc_type` code before being returned

### Requirement: Recommended embedding model
The system SHALL use `intfloat/multilingual-e5-small` (384 dimensions) as the default embedding model, configurable via environment variable `EMBEDDING_MODEL_NAME`.

#### Scenario: Model configurable via env var
- **WHEN** `EMBEDDING_MODEL_NAME=VoVanPhuc/sup-SimCSE-VietNamese-phobert-base` is set
- **THEN** the embedding service SHALL load the specified model instead of the default

### Requirement: Fallback when semantic unavailable
When the embedding service is not running or the `document_embeddings` table has no data, `search_mode=semantic` SHALL fall back to keyword search with a warning in the response.

#### Scenario: Graceful fallback
- **WHEN** `search_mode=semantic` is requested but no embeddings exist
- **THEN** the response SHALL include `"search_mode_used": "keyword"` and `"warning": "semantic_not_configured"` and return keyword results normally
