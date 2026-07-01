# dms-docker Specification

## Purpose
TBD - created by archiving change build-dms-engine. Update Purpose after archive.
## Requirements
### Requirement: Dockerfile for dms-engine
The system SHALL provide a `Dockerfile` at `src/dms-engine/Dockerfile` using a multi-stage build: a `builder` stage that installs Node.js dependencies (including native `better-sqlite3`), and a production stage based on `node:22-alpine` that contains only runtime files.

#### Scenario: Docker image builds successfully
- **WHEN** `docker build -t dms-engine ./src/dms-engine` is run
- **THEN** the build completes without error and the resulting image starts the ASP.NET Core server on port 8080

#### Scenario: Uploaded files persist via volume mount
- **WHEN** the container is started with `-v ./data/dms:/app/data/dms`
- **THEN** uploaded files and the SQLite database are stored on the host and persist across container restarts

---

### Requirement: docker-compose.yml integration
The `docker-compose.yml` at the project root SHALL include a `dms-engine` service entry that:
- Builds from `src/dms-engine/`
- Exposes port `8080` (host) mapped to container port `8080`
- Mounts `./data/dms:/app/data/dms` as a volume
- Sets `OCR_ENGINE_URL` pointing to the `ocr-engine` service
- Depends on `ocr-engine` (soft dependency via `depends_on`)

#### Scenario: DMS engine starts via docker compose
- **WHEN** `docker compose up dms-engine` is run
- **THEN** the service starts, creates the SQLite DB if absent, and responds to `GET /health` with HTTP 200

#### Scenario: DMS calls OCR engine by service name
- **WHEN** both services are running in the same compose network
- **THEN** DMS resolves `ocr-engine` hostname via Docker DNS and successfully calls `POST /extract`

---

### Requirement: Environment variable configuration
The service SHALL read configuration from environment variables with safe defaults:

| Variable | Default | Description |
|---|---|---|
| `PORT` | `8080` | HTTP listen port |
| `OCR_ENGINE_URL` | `http://ocr-engine:8000` | Base URL for OCR service |
| `DATA_DIR` | `/app/data/dms` | Root directory for uploads and SQLite DB |
| `DB_PATH` | `${DATA_DIR}/dms.sqlite` | SQLite database file path |
| `UPLOAD_DIR` | `${DATA_DIR}/uploads` | Directory for stored document files |

#### Scenario: Default configuration without env vars
- **WHEN** the service starts with no environment variables set
- **THEN** it uses all default values and starts successfully

