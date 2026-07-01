## ADDED Requirements

### Requirement: Create new chat session
The system SHALL allow clients to create a new chat session with a unique identifier and auto-generated title.

#### Scenario: Session created successfully
- **WHEN** client sends `POST /api/sessions` with no body
- **THEN** system creates a new session with a UUID, sets `title` to "New Chat", `created_at` and `updated_at` to current UTC time, and returns `{ id, title, created_at, updated_at }`

### Requirement: List all sessions
The system SHALL return all sessions sorted by `updated_at` descending.

#### Scenario: Sessions returned in recency order
- **WHEN** client sends `GET /api/sessions`
- **THEN** system returns an array of session objects ordered by most recently updated first

#### Scenario: Empty list when no sessions exist
- **WHEN** no sessions have been created
- **THEN** `GET /api/sessions` returns an empty array `[]`

### Requirement: Get session with messages
The system SHALL return a session's details along with its full message history.

#### Scenario: Session with messages returned
- **WHEN** client sends `GET /api/sessions/{id}`
- **THEN** system returns session metadata and a `messages` array ordered by `created_at` ascending

#### Scenario: Non-existent session returns 404
- **WHEN** client requests a session ID that does not exist
- **THEN** system returns HTTP 404 with `{ detail: "Session not found" }`

### Requirement: Update session title
The system SHALL allow clients to rename a session.

#### Scenario: Title updated successfully
- **WHEN** client sends `PATCH /api/sessions/{id}` with `{ "title": "new title" }`
- **THEN** system updates the title and `updated_at`, returns the updated session object

### Requirement: Delete session with cascade
The system SHALL delete a session and all its associated messages atomically.

#### Scenario: Session and messages deleted
- **WHEN** client sends `DELETE /api/sessions/{id}`
- **THEN** system removes the session row and all messages with matching `session_id`, returns HTTP 204

### Requirement: Persist messages per session
The system SHALL store every user message and assistant response in the `messages` table linked to their session.

#### Scenario: User message persisted
- **WHEN** a chat request is received for session `{id}`
- **THEN** the user's message is inserted into `messages` with `role="user"` and `session_id={id}` before invoking the agent

#### Scenario: Assistant message persisted after streaming
- **WHEN** the agent finishes generating a response
- **THEN** the complete assistant message (including `tool_calls` JSON if any) is inserted into `messages` with `role="assistant"`

### Requirement: Auto-title session from first message
The system SHALL automatically set the session title from the first user message when the session title is "New Chat".

#### Scenario: Title set from first message
- **WHEN** a chat request is the first message in a session whose title is "New Chat"
- **THEN** system updates the session title to the first 50 characters of the user's message
