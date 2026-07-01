## ADDED Requirements

### Requirement: Search documents filtered by signer
The API SHALL accept an optional `signer` query parameter on `GET /api/documents/search`. When provided, results SHALL be limited to documents whose `signer` field contains the supplied value (case-insensitive partial match).

#### Scenario: Filter by partial signer name returns matching documents
- **WHEN** a `GET /api/documents/search?signer=Nguyễn` request is made
- **THEN** only documents whose `signer` contains "Nguyễn" are returned

#### Scenario: Filter by signer combined with keyword returns intersection
- **WHEN** `GET /api/documents/search?q=quyết định&signer=Trần` is requested
- **THEN** only documents matching both the keyword and the signer filter are returned

#### Scenario: No documents match signer filter
- **WHEN** `GET /api/documents/search?signer=XYZUnknown` is requested
- **THEN** an empty `results` list is returned with `total: 0`
