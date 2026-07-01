## ADDED Requirements

### Requirement: Two-column chat layout
The system SHALL render a two-column layout: a session sidebar on the left and a chat area on the right.

#### Scenario: Layout renders on load
- **WHEN** user opens `http://localhost:8020` in a browser
- **THEN** page displays a session list sidebar and an empty chat area with a message input

### Requirement: Session sidebar management
The system SHALL display all sessions in the sidebar, allow creating new sessions, switching between them, and deleting them.

#### Scenario: Create new session
- **WHEN** user clicks "New Chat"
- **THEN** a new session is created via `POST /api/sessions` and selected immediately

#### Scenario: Switch session
- **WHEN** user clicks a session in the sidebar
- **THEN** the chat area loads and displays that session's full message history

#### Scenario: Delete session
- **WHEN** user clicks the delete icon on a session
- **THEN** `DELETE /api/sessions/{id}` is called and the session is removed from the sidebar

### Requirement: Message rendering with role distinction
The system SHALL display user messages on the right and assistant messages on the left, visually distinguished by color or alignment.

#### Scenario: User message displayed right-aligned
- **WHEN** a user message is added to the chat
- **THEN** it appears right-aligned with a distinct background color

#### Scenario: Assistant message displayed left-aligned
- **WHEN** an assistant message is received
- **THEN** it appears left-aligned with a different background color

### Requirement: Streaming message display
The system SHALL display assistant messages token-by-token as they arrive via SSE, with a typing indicator while streaming is in progress.

#### Scenario: Tokens appended in real time
- **WHEN** `token` events are received from the SSE stream
- **THEN** each token is appended to the current assistant message bubble immediately

#### Scenario: Typing indicator shown during streaming
- **WHEN** an SSE stream is open and not yet completed
- **THEN** a typing indicator is visible in the chat area

### Requirement: Tool call collapsible disclosure
The system SHALL display tool calls as collapsible items within the chat so users can inspect tool names, arguments, and results.

#### Scenario: Tool call collapsed by default
- **WHEN** a `tool_call` event is received
- **THEN** a collapsed item labeled "▶ [tool] <tool_name>" appears in the assistant message

#### Scenario: Tool call expanded on click
- **WHEN** user clicks the tool call item
- **THEN** it expands to show the arguments and the corresponding tool result

### Requirement: Settings panel for LLM configuration
The system SHALL provide a settings panel that allows the user to change `LLM_BASE_URL` and `LLM_MODEL` without restarting the server.

#### Scenario: Settings saved and applied
- **WHEN** user opens the settings panel, changes the model or base URL, and clicks Save
- **THEN** subsequent chat requests use the updated configuration

### Requirement: Auto-scroll to latest message
The system SHALL automatically scroll the chat area to the latest message as new content arrives.

#### Scenario: Chat scrolls on new message
- **WHEN** a new message or token is added to the chat area
- **THEN** the chat area scrolls to the bottom automatically
