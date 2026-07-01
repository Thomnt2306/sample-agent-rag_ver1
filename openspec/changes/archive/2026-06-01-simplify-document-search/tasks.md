## 1. Database Migration

- [ ] 1.1 Add EF Core migration `DropFts5Table` to drop `documents_fts` virtual table and all three triggers (`documents_fts_insert`, `documents_fts_update`, `documents_fts_delete`)
- [ ] 1.2 Implement the Down method of the migration to recreate the FTS5 table and triggers (for rollback support)

## 2. Backend — DocumentRepository

- [ ] 2.1 Rewrite `ExecuteAdvancedSearchQuery` to replace FTS5 MATCH + UNION with a single LIKE query across `subject`, `doc_number`, `extracted_text`, `summarized_text`, `document_code`, `dossier_code`
- [ ] 2.2 Add `signer` filter clause to `ExecuteAdvancedSearchQuery` (LIKE partial match, same as `issuing_org`)
- [ ] 2.3 Update `AddSearchParams` to add `@signer` and `@likeQuery` parameters; remove FTS-only `@query` parameter
- [ ] 2.4 Update `SearchDocuments` method signature to add `signer` parameter and remove `searchMode`; remove `modeUsed` / `warning` return values

## 3. Backend — DocumentsController

- [ ] 3.1 Add `signer` query parameter to `Search` action
- [ ] 3.2 Remove `search_mode` query parameter from `Search` action
- [ ] 3.3 Remove `search_mode_used` and `warning` from the search response dictionary
- [ ] 3.4 Update `hasAnyCriteria` check to include `signer`
- [ ] 3.5 Pass `signer` to `_repo.SearchDocuments()`

## 4. MCP Layer — client.py

- [ ] 4.1 Add `signer` parameter to `search_documents` function signature
- [ ] 4.2 Remove `search_mode` parameter from `search_documents` function signature
- [ ] 4.3 Add `signer` to the `params` dict when provided; remove `search_mode` from params

## 5. MCP Layer — tools/documents.py

- [ ] 5.1 Add `signer` parameter to `search_documents` tool signature with type annotation `str | None = None`
- [ ] 5.2 Remove `search_mode` parameter from `search_documents` tool signature
- [ ] 5.3 Update docstring: add `signer` arg description, remove FTS5 references, remove `search_mode` arg, remove `search_mode_used` / `warning` from Returns
- [ ] 5.4 Pass `signer` to `dms_client.search_documents()`; remove `search_mode` argument
