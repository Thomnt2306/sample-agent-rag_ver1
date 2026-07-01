## ADDED Requirements

### Requirement: Langfuse tracing integration
The system SHALL integrate Langfuse `CallbackHandler` into the LangGraph agent execution pipeline so that every agent invocation is automatically traced without modifying individual graph nodes.

#### Scenario: Trace created per conversation turn
- **WHEN** a user sends a message and `stream_agent_events()` is invoked
- **THEN** a new Langfuse trace is created with the `session_id` as the session context and the user message as trace input

#### Scenario: Disabled when LANGFUSE_ENABLED is false
- **WHEN** `LANGFUSE_ENABLED=false` or Langfuse env vars are not set
- **THEN** `stream_agent_events()` runs without any callback handler and chatbot behavior is identical to non-instrumented state

---

### Requirement: LLM span metrics capture
The system SHALL capture LLM-level metrics for every `call_llm` node execution including prompt tokens, completion tokens, total tokens, model name, and end-to-end latency.

#### Scenario: Token counts recorded
- **WHEN** the LLM returns a response (streaming or non-streaming)
- **THEN** Langfuse records `prompt_tokens`, `completion_tokens`, and `total_tokens` in the LLM span

#### Scenario: Model name recorded
- **WHEN** a trace span is created for an LLM call
- **THEN** the `model` field in Langfuse reflects the actual model name from the active LLM configuration

---

### Requirement: Time-to-first-token (TTFT) measurement
The system SHALL measure and record TTFT — the elapsed time from when `stream_agent_events()` starts until the first streaming token is received from the LLM.

#### Scenario: TTFT captured on first token
- **WHEN** the `on_chat_model_stream` event fires for the first time in a graph invocation
- **THEN** the TTFT (in milliseconds) is recorded as a score or metadata on the Langfuse trace

#### Scenario: TTFT not recorded if no tokens produced
- **WHEN** the LLM returns no streaming tokens (e.g., only tool calls)
- **THEN** no TTFT score is recorded and no error is raised

---

### Requirement: Tool call spans
The system SHALL record every MCP tool call as a child span within the parent trace, capturing the tool name, input arguments, and output result.

#### Scenario: Tool call span created
- **WHEN** a tool is called during `call_tools` node execution
- **THEN** a child span appears in Langfuse under the parent trace with the tool name, input args, and output result

#### Scenario: Failed tool call recorded
- **WHEN** a tool call raises an exception or returns an error result
- **THEN** the span is marked with error status and the error message is captured

---

### Requirement: Session and user context on traces
The system SHALL attach `session_id` to every Langfuse trace so that all turns of a conversation can be grouped and filtered in the Langfuse dashboard.

#### Scenario: Session ID propagated to trace
- **WHEN** `stream_agent_events(messages, session_id)` is called
- **THEN** the Langfuse trace has `session_id` set to the provided value

---

### Requirement: Langfuse configuration via environment variables
The system SHALL read all Langfuse connection settings from environment variables with safe defaults so that Langfuse can be enabled or disabled without code changes.

#### Scenario: Langfuse enabled with valid credentials
- **WHEN** `LANGFUSE_ENABLED=true`, `LANGFUSE_HOST`, `LANGFUSE_PUBLIC_KEY`, and `LANGFUSE_SECRET_KEY` are all set
- **THEN** the `CallbackHandler` is initialized and traces are sent to the configured Langfuse host

#### Scenario: Langfuse disabled by default
- **WHEN** `LANGFUSE_ENABLED` is not set or set to `false`
- **THEN** no `CallbackHandler` is created and no tracing data is sent

---

### Requirement: Langfuse self-hosted Docker Compose service
The system SHALL provide a `docker-compose.yml` configuration with a Langfuse server and its PostgreSQL dependency, gated behind a Docker Compose profile named `observability`.

#### Scenario: Observability profile starts Langfuse
- **WHEN** `docker compose --profile observability up` is run
- **THEN** both `langfuse` and `langfuse-db` services start and the Langfuse UI is accessible at `http://localhost:3000`

#### Scenario: Default profile does not start Langfuse
- **WHEN** `docker compose up` is run without the `observability` profile
- **THEN** neither `langfuse` nor `langfuse-db` services are started
