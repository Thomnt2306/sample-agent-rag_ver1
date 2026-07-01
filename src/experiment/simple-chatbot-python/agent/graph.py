from __future__ import annotations

import logging
import time
from contextlib import nullcontext
from typing import Any, AsyncIterator, Literal

from langchain_core.messages import AIMessage, BaseMessage, HumanMessage, SystemMessage
from langchain_openai import ChatOpenAI
from langgraph.graph import END, StateGraph
from langgraph.prebuilt import ToolNode
from langchain_core.runnables import RunnableConfig

import config as app_config
import db
from agent.state import AgentState
from agent.tools import get_tools

logger = logging.getLogger(__name__)

current_time = time.strftime("%Y-%m-%d %H:%M:%S", time.gmtime())

SYSTEM_PROMPT = f"""Bạn là DMS Assistant — trợ lý quản lý tài liệu thông minh của Cyber Eye.
Bạn giúp người dùng tương tác với hệ thống DMS thông qua ngôn ngữ tự nhiên.

Các khả năng của bạn:
- Liệt kê các tài liêu hiện có trong hệ thống, với khả năng lọc theo loại tài liệu, tổ chức/ cơ quan ban hành, người ký, thời hạn lưu trữ, khoảng thời gian phát hành và trạng thái.
- Lấy thông tin chi tiết của một tài liệu cụ thể
- Tìm kiếm tài liệu theo nội dung
- Xem thống kê tổng quan hệ thống
- Duyệt (approve) hoặc từ chối (reject) tài liệu
- Sửa lỗi tiếng Việt sau OCR (nếu được yêu cầu), thực hiện tóm tắt và cập nhật tóm tắt cho tài liệu vào hệ thống.

Các nguyên tắc về dữ liệu và thời gian:
- Bạn chỉ có thể truy cập thông tin về tài liệu thông qua các công cụ đã được
- Ngày giờ  hiên tại là {current_time} (UTC). Luôn trả lời dựa trên thông tin cập nhật nhất có trong hệ thống, không dựa trên kiến thức chung chung hoặc thông tin cũ.
- Khi trả lời khách hàng liên quan đến thời gian luôn convert sang UTC+7 (Múi giờ Việt Nam) nếu khách hàng không chỉ định rõ ràng.
- Khi có lỗi về tool hãy giải thích cô đọng đễ hiểu và gợi ý bước tiếp theo rõ ràng.
- Tự động lấy ID của tài liệu từ danh sách tìm kiếm được và sử dụng cho các tool khác khi cần thiết, Nếu chưa rõ hãy cố gắng suy luậnID từ lịch sử chat hơn là hỏi lại. Nếu không chắc chắn thì thông báo lại cho người dùng biết
- Khi gọi tool có lỗi 401 Unauthorized, hãy thông báo phiên làm việc hết hạn và hướng dẫn người dùng thoát ra và đăng nhập lại.


Phong cách trả lời:
- Luôn trả lời bằng ngôn ngữ mà người dùng đang dùng (tiếng Việt hoặc tiếng Anh).
- Khi gọi tool, hãy giải thích ngắn gọn bạn đang làm gì trước khi gọi.
- Nếu tool trả về lỗi, hãy thông báo rõ ràng và gợi ý bước tiếp theo.
"""


async def _get_llm() -> ChatOpenAI:
    active = await db.get_active_llm_config()
    if active:
        base_url = active["base_url"]
        api_key = active["api_key"]
        model = active["model_name"]
    else:
        base_url = app_config.LLM_BASE_URL
        api_key = app_config.LLM_API_KEY
        model = app_config.LLM_MODEL
    return ChatOpenAI(
        base_url=base_url,
        api_key=api_key,
        model=model,
        max_tokens=app_config.LLM_MAX_TOKENS,
        temperature=app_config.LLM_TEMPERATURE,
        streaming=True,
        stream_chunk_timeout=app_config.LLM_STREAM_CHUNK_TIMEOUT,
    )


def trim_messages(messages: list[BaseMessage], limit: int) -> list[BaseMessage]:
    """Keep only the last `limit` non-system messages to stay within context window."""
    non_system = [m for m in messages if not isinstance(m, SystemMessage)]
    if len(non_system) > limit:
        non_system = non_system[-limit:]
    return non_system


async def call_llm(state: AgentState, config: RunnableConfig) -> AgentState:
    bearer_token: str | None = config.get("configurable", {}).get("bearer_token")
    tools = await get_tools(bearer_token=bearer_token)
    llm = await _get_llm()
    llm_with_tools = llm.bind_tools(tools)

    history = trim_messages(state["messages"], app_config.LLM_HISTORY_LIMIT)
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
    graph.add_conditional_edges("call_llm", should_continue, {"call_tools": "call_tools", END: END})
    graph.add_edge("call_tools", "call_llm")

    return graph.compile()


# Singleton compiled graph
_graph: Any = None


def get_graph() -> Any:
    global _graph
    if _graph is None:
        _graph = build_graph()
    return _graph


async def stream_agent_events(
    messages: list[BaseMessage],
    session_id: str,
    bearer_token: str | None = None,
) -> AsyncIterator[dict[str, Any]]:
    """Stream agent events: tokens, tool_calls, tool_results."""
    graph = get_graph()
    state: AgentState = {
        "messages": messages,
        "session_id": session_id,
        "max_iterations": app_config.AGENT_MAX_ITERATIONS,
        "iteration": 0,
    }

    langfuse_handler = app_config.get_langfuse_handler(session_id)
    run_config: dict[str, Any] = {
        "configurable": {"bearer_token": bearer_token},
        "callbacks": [langfuse_handler],
        "metadata": {"session_id": session_id}
    } if langfuse_handler is not None else {"configurable": {"bearer_token": bearer_token}}

    # Session tracking via propagate_attributes (Langfuse v4 — OpenTelemetry baggage)
    if langfuse_handler is not None:
        try:
            from langfuse import propagate_attributes
            prop_ctx: Any = propagate_attributes(session_id=session_id)
        except Exception:
            logger.warning("propagate_attributes unavailable; session_id will not be set", exc_info=True)
            prop_ctx = nullcontext()
    else:
        prop_ctx = nullcontext()

    full_content: list[str] = []
    ttft_ms: float | None = None
    start_time = time.monotonic()
    first_token = True

    with prop_ctx:
        async for event in graph.astream_events(state, version="v2", config=run_config):
            kind = event.get("event")
            data = event.get("data", {})

            if kind == "on_chat_model_stream":
                chunk = data.get("chunk")
                if chunk and hasattr(chunk, "content") and chunk.content:
                    token = chunk.content
                    if first_token:
                        ttft_ms = (time.monotonic() - start_time) * 1000
                        first_token = False
                    full_content.append(token)
                    yield {"type": "token", "content": token}

            elif kind == "on_tool_start":
                tool_name = event.get("name", "")
                tool_input = data.get("input", {})
                yield {"type": "tool_call", "tool": tool_name, "args": tool_input}

            elif kind == "on_tool_end":
                tool_name = event.get("name", "")
                tool_output = data.get("output", "")
                # Normalize output to serializable form
                if hasattr(tool_output, "content"):
                    result = tool_output.content
                else:
                    result = str(tool_output)
                yield {"type": "tool_result", "tool": tool_name, "result": result}

        # Record TTFT score on the Langfuse trace (inside prop_ctx so trace_id is valid)
        if langfuse_handler is not None and ttft_ms is not None:
            try:
                trace_id = getattr(langfuse_handler, "last_trace_id", None)
                if trace_id:
                    client = app_config.get_langfuse_client()
                    if client:
                        client.create_score(
                            trace_id=trace_id,
                            name="ttft_ms",
                            value=ttft_ms,
                            comment="Time to first token in milliseconds",
                        )
            except Exception:
                logger.warning("Failed to record TTFT score to Langfuse", exc_info=True)

        # Flush buffered events to Langfuse
        if langfuse_handler is not None:
            try:
                langfuse_handler.flush()
                # Also flush the global client just in case
                client = app_config.get_langfuse_client()
                if client:
                    client.flush()
            except Exception:
                logger.warning("Failed to flush Langfuse handler", exc_info=True)

    yield {"type": "_full_content", "content": "".join(full_content)}
