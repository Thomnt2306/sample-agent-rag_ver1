## ADDED Requirements

### Requirement: SSE streaming chat endpoint
The system SHALL accept a user message and stream the agent's response as Server-Sent Events on `POST /api/sessions/{session_id}/chat`.

#### Scenario: Successful streaming response
- **WHEN** client sends `POST /api/sessions/{id}/chat` with `{ "message": "..." }` and `Accept: text/event-stream`
- **THEN** server responds with `Content-Type: text/event-stream` and streams events until a `done` event is sent

#### Scenario: Session not found
- **WHEN** the provided `session_id` does not exist
- **THEN** server returns HTTP 404 before opening the stream

### Requirement: Token event per LLM output token
The system SHALL emit a `token` event for each token produced by the LLM during streaming.

#### Scenario: Tokens streamed incrementally
- **WHEN** LLM generates response tokens
- **THEN** each token is emitted as `data: {"type": "token", "content": "<token>"}\n\n` immediately

### Requirement: Tool call and result events
The system SHALL emit `tool_call` and `tool_result` events when the agent executes MCP tools.

#### Scenario: Tool call announced before execution
- **WHEN** agent decides to call a tool
- **THEN** event `data: {"type": "tool_call", "tool": "<name>", "args": {...}}\n\n` is emitted before tool execution

#### Scenario: Tool result emitted after execution
- **WHEN** tool returns a result
- **THEN** event `data: {"type": "tool_result", "tool": "<name>", "result": {...}}\n\n` is emitted

### Requirement: Done event on completion
The system SHALL emit a `done` event with the saved message ID when the agent finishes.

#### Scenario: Done event closes stream
- **WHEN** agent produces a final answer and it is persisted to SQLite
- **THEN** event `data: {"type": "done", "message_id": "<uuid>"}\n\n` is emitted and the stream closes

### Requirement: Error event on failure
The system SHALL emit an `error` event if any unrecoverable error occurs during agent execution.

#### Scenario: LLM unreachable
- **WHEN** the LLM endpoint is unavailable
- **THEN** event `data: {"type": "error", "message": "LLM service unavailable"}\n\n` is emitted and the stream closes

#### Scenario: MCP tool call fails
- **WHEN** a tool returns an error response
- **THEN** the error result is forwarded to the LLM as a tool message so the agent can handle it gracefully; an `error` event is only emitted for unrecoverable failures
