## ADDED Requirements

### Requirement: Load MCP tools at startup
The system SHALL load all available tools from the `dms-mcp` MCP server once during application startup and cache them for reuse.

#### Scenario: Tools loaded on startup
- **WHEN** the FastAPI application starts
- **THEN** system connects to `MCP_SERVER_URL` via Streamable-HTTP transport, retrieves all tools, and caches them in memory

#### Scenario: Graceful degradation when MCP unavailable
- **WHEN** `dms-mcp` is not reachable at startup
- **THEN** system starts successfully but records an error; tools are lazy-loaded on first request and an appropriate error is returned to the user if MCP remains unavailable

### Requirement: ReAct agent graph with tool calling loop
The system SHALL implement a LangGraph ReAct graph that loops between `call_llm` and `call_tools` nodes until the LLM produces a final answer or the iteration limit is reached.

#### Scenario: LLM produces final answer directly
- **WHEN** LLM responds without any tool calls
- **THEN** agent transitions to END and returns the response text

#### Scenario: LLM calls a tool
- **WHEN** LLM response contains one or more `tool_calls`
- **THEN** agent executes `call_tools` node, appends tool results to messages, and loops back to `call_llm`

#### Scenario: Iteration limit reached
- **WHEN** the agent has looped `AGENT_MAX_ITERATIONS` times without reaching a final answer
- **THEN** agent terminates and returns a message indicating the limit was reached

### Requirement: System prompt with DMS context
The system SHALL inject a fixed system prompt that describes the agent's role, available capabilities, and language instructions.

#### Scenario: System prompt included in every LLM call
- **WHEN** the agent invokes the LLM
- **THEN** the first message in the messages list SHALL be the system prompt regardless of session history

### Requirement: Message history trimming
The system SHALL trim the message history sent to the LLM to stay within context window limits.

#### Scenario: History trimmed to last N messages
- **WHEN** the session contains more messages than `LLM_HISTORY_LIMIT` (default 20)
- **THEN** agent sends only the system prompt and the last `LLM_HISTORY_LIMIT` messages to the LLM

### Requirement: Multi-turn context preservation
The agent SHALL use the full session message history (subject to trimming) so that follow-up references to earlier results are resolved correctly.

#### Scenario: Reference to previous tool result
- **WHEN** user says "approve the first one in that list" after a previous list_documents call
- **THEN** agent uses prior messages to resolve the document ID and calls the approve tool correctly
