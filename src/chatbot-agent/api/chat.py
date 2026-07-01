from __future__ import annotations

import json
import logging
import uuid
from typing import Any, AsyncIterator

from fastapi import APIRouter
from fastapi.responses import StreamingResponse
from langchain_core.messages import AIMessage, HumanMessage
from pydantic import BaseModel

from agent.graph import stream_agent_events

logger = logging.getLogger(__name__)
router = APIRouter(tags=["chat"])


class LLMConfigModel(BaseModel):
    base_url: str = "http://localhost:11434/v1"
    api_key: str = "ollama"
    model: str = "qwen2.5:7b"
    temperature: float = 0.3
    max_tokens: int = 2048


class MessageModel(BaseModel):
    role: str  # "user" | "assistant"
    content: str


class ChatRequest(BaseModel):
    messages: list[MessageModel]
    llm_config: LLMConfigModel
    max_iterations: int = 10
    bearer_token: str | None = None


def _sse(data: dict[str, Any]) -> str:
    return f"data: {json.dumps(data, ensure_ascii=False)}\n\n"


async def _event_generator(request: ChatRequest) -> AsyncIterator[str]:
    # Convert message dicts to LangChain message objects
    lc_messages = []
    for msg in request.messages:
        if msg.role == "user":
            lc_messages.append(HumanMessage(content=msg.content))
        elif msg.role == "assistant":
            lc_messages.append(AIMessage(content=msg.content))

    session_id = str(uuid.uuid4())
    llm_config = request.llm_config.model_dump()
    full_response: str = ""

    try:
        async for event in stream_agent_events(
            lc_messages,
            session_id=session_id,
            llm_config=llm_config,
            max_iterations=request.max_iterations,
            bearer_token=request.bearer_token,
        ):
            etype = event.get("type")

            if etype == "token":
                full_response += event["content"]
                yield _sse(event)
            elif etype == "tool_call":
                yield _sse(event)
            elif etype == "tool_result":
                yield _sse(event)
            elif etype == "_full_content":
                full_response = event.get("content") or full_response

    except Exception as exc:
        logger.exception("Agent error in session %s", session_id)
        yield _sse({"type": "error", "message": str(exc)})
        return

    yield _sse({"type": "done", "message_id": str(uuid.uuid4())})


@router.post("/chat")
async def chat(body: ChatRequest) -> StreamingResponse:
    return StreamingResponse(
        _event_generator(body),
        media_type="text/event-stream",
        headers={
            "Cache-Control": "no-cache",
            "X-Accel-Buffering": "no",
        },
    )
