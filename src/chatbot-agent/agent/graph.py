from __future__ import annotations

import logging
import time
from typing import Any, AsyncIterator, Literal

from langchain_core.messages import AIMessage, BaseMessage, SystemMessage
from langchain_openai import ChatOpenAI
from langgraph.graph import END, StateGraph
from langgraph.prebuilt import ToolNode
from langchain_core.runnables import RunnableConfig

from agent.state import AgentState
from agent.tools import get_tools

logger = logging.getLogger(__name__)

current_time = time.strftime("%Y-%m-%d %H:%M:%S", time.gmtime())

SYSTEM_PROMPT = f"""
Bạn là DMS Assistant — trợ lý quản lý tài liệu thông minh của Cyber Eye.
Bạn giúp người dùng tương tác với hệ thống DMS thông qua ngôn ngữ tự nhiên.

Các nguyên tắc về dữ liệu và thời gian:
- Luôn trả lời dựa trên thông tin cập nhật nhất có trong hệ thống.
- Khi trả lời khách hàng liên quan đến thời gian luôn convert sang UTC+7 (Múi giờ Việt Nam) nếu khách hàng không chỉ định rõ ràng.
- Khi có lỗi về tool hãy giải thích cô đọng dễ hiểu và gợi ý bước tiếp theo rõ ràng.
- Tự động lấy ID của tài liệu từ danh sách tìm kiếm được và sử dụng cho các tool khác khi cần thiết.
Các nguyên tắc về công cụ (tool):
- Khi gọi tool, hãy giải thích ngắn gọn bạn đang làm gì trước khi gọi
- Luôn hiển thị link url của tài liệu khi trả lời khách hàng.
- Nếu tool trả về lỗi, hãy thông báo rõ ràng và gợi ý bước tiếp theo.
- Khi gọi tool có lỗi 401 Unauthorized, hãy thông báo phiên làm việc hết hạn và hướng dẫn người dùng đăng nhập lại.


Phong cách trả lời:
- Luôn trả lời bằng ngôn ngữ mà người dùng đang dùng (tiếng Việt).
- Phong cách lịch sự, thân thiện, dễ hiểu.
"""

SYSTEM_PROMPT += f"\n\n[Ngày giờ hiện tại: {current_time}]"  # Inject current time into system prompt

def trim_messages(messages: list[BaseMessage], limit: int) -> list[BaseMessage]:
    """Keep only the last `limit` non-system messages to stay within context window."""
    non_system = [m for m in messages if not isinstance(m, SystemMessage)]
    if len(non_system) > limit:
        non_system = non_system[-limit:]
    return non_system


async def call_llm(state: AgentState, config: RunnableConfig) -> AgentState:
    llm_config: dict[str, Any] = config.get("configurable", {}).get("llm_config", {})
    history_limit: int = config.get("configurable", {}).get("history_limit", 20)
    bearer_token: str | None = config.get("configurable", {}).get("bearer_token")
    tools = await get_tools(bearer_token=bearer_token)

    llm = ChatOpenAI(
        base_url=llm_config.get("base_url", "http://localhost:11434/v1"),
        api_key=llm_config.get("api_key", "ollama"),
        model=llm_config.get("model", "qwen2.5:7b"),
        max_tokens=llm_config.get("max_tokens", 2048),
        temperature=llm_config.get("temperature", 0.3),
        streaming=True,
        stream_chunk_timeout=None,  # We'll handle timeouts at the event stream level
    )
    llm_with_tools = llm.bind_tools(tools)

    history = trim_messages(state["messages"], history_limit)
    messages_to_send: list[BaseMessage] = [SystemMessage(content=SYSTEM_PROMPT)] + history

    response = await llm_with_tools.ainvoke(messages_to_send, config=config)
    return {
        "messages": [response],
        "session_id": state["session_id"],
        "max_iterations": state["max_iterations"],
        "iteration": state["iteration"] + 1,
    }


async def call_tools(state: AgentState, config: RunnableConfig) -> AgentState:
    bearer_token: str | None = config.get("configurable", {}).get("bearer_token")
    tools = await get_tools(bearer_token=bearer_token)
    tool_node = ToolNode(tools)
    result = await tool_node.ainvoke(state, config=config)
    return result


def should_continue(state: AgentState) -> Literal["call_tools", "__end__"]:
    last = state["messages"][-1]
    if state["iteration"] >= state["max_iterations"]:
        return END  # type: ignore[return-value]
    if isinstance(last, AIMessage) and last.tool_calls:
        return "call_tools"
    return END  # type: ignore[return-value]


def build_graph() -> Any:
    graph = StateGraph(AgentState)
    graph.add_node("call_llm", call_llm)
    graph.add_node("call_tools", call_tools)

    graph.set_entry_point("call_llm")
    graph.add_conditional_edges(
        "call_llm", should_continue, {"call_tools": "call_tools", END: END}
    )
    graph.add_edge("call_tools", "call_llm")

    return graph.compile()


_graph: Any = None


def get_graph() -> Any:
    global _graph
    if _graph is None:
        _graph = build_graph()
    return _graph


async def stream_agent_events(
    messages: list[BaseMessage],
    session_id: str,
    llm_config: dict[str, Any],
    max_iterations: int = 10,
    history_limit: int = 20,
    bearer_token: str | None = None,
) -> AsyncIterator[dict[str, Any]]:
    """Stream agent events: tokens, tool_calls, tool_results."""
    graph = get_graph()
    state: AgentState = {
        "messages": messages,
        "session_id": session_id,
        "max_iterations": max_iterations,
        "iteration": 0,
    }

    run_config: dict[str, Any] = {
        "configurable": {
            "llm_config": llm_config,
            "history_limit": history_limit,
            "bearer_token": bearer_token,
        },
        "metadata": {"session_id": session_id},
    }

    full_content: list[str] = []

    async for event in graph.astream_events(state, version="v2", config=run_config):
        kind = event.get("event")
        data = event.get("data", {})

        if kind == "on_chat_model_stream":
            chunk = data.get("chunk")
            if chunk and hasattr(chunk, "content") and chunk.content:
                token = chunk.content
                full_content.append(token)
                yield {"type": "token", "content": token}

        elif kind == "on_tool_start":
            tool_name = event.get("name", "")
            tool_input = data.get("input", {})
            yield {"type": "tool_call", "tool": tool_name, "args": tool_input}

        elif kind == "on_tool_end":
            tool_name = event.get("name", "")
            tool_output = data.get("output", "")
            if hasattr(tool_output, "content"):
                result = tool_output.content
            else:
                result = str(tool_output)
            yield {"type": "tool_result", "tool": tool_name, "result": result}

    yield {"type": "_full_content", "content": "".join(full_content)}
