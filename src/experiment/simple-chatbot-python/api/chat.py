from __future__ import annotations

import json
import logging
from typing import Any, AsyncIterator

from fastapi import APIRouter, HTTPException, Request
from fastapi.responses import StreamingResponse
from langchain_core.messages import HumanMessage
from pydantic import BaseModel

import db
from agent.graph import stream_agent_events

logger = logging.getLogger(__name__)
router = APIRouter(tags=["chat"])


class ChatRequest(BaseModel):
    message: str


def _sse(data: dict[str, Any]) -> str:
    return f"data: {json.dumps(data, ensure_ascii=False)}\n\n"


async def _event_generator(
    session_id: str,
    user_message: str,
    bearer_token: str | None = None,
) -> AsyncIterator[str]:
    logger.info("chat: session=%s user_msg_len=%d auth=%s", session_id, len(user_message), "yes" if bearer_token else "no")
    # Persist user message
    await db.add_message(session_id, "user", user_message)

    # Auto-title: update session title from first message
    session = await db.get_session(session_id)
    if session and session["title"] == "New Chat":
        auto_title = user_message[:50].strip()
        await db.update_session_title(session_id, auto_title)

    # Build history for LLM
    history_rows = await db.get_messages(session_id)
    messages = []
    for row in history_rows:
        if row["role"] == "user":
            messages.append(HumanMessage(content=row["content"]))
        elif row["role"] == "assistant":
            from langchain_core.messages import AIMessage
            messages.append(AIMessage(content=row["content"]))

    full_response: str = ""
    tool_calls_log: list[dict] = []
    pending_tool_call: dict | None = None

    try:
        async for event in stream_agent_events(messages, session_id, bearer_token=bearer_token):
            etype = event.get("type")

            if etype == "token":
                full_response += event["content"]
                yield _sse(event)

            elif etype == "tool_call":
                pending_tool_call = {"tool": event["tool"], "args": event["args"]}
                tool_calls_log.append(pending_tool_call)
                yield _sse(event)

            elif etype == "tool_result":
                if pending_tool_call and pending_tool_call["tool"] == event["tool"]:
                    pending_tool_call["result"] = event["result"]
                yield _sse(event)

            elif etype == "_full_content":
                # Internal marker — capture full content for persistence
                full_response = event["content"] or full_response

    except Exception as exc:
        logger.exception("Agent error in session %s", session_id)
        yield _sse({"type": "error", "message": str(exc)})
        return

    # Persist assistant message
    msg = await db.add_message(
        session_id,
        "assistant",
        full_response,
        tool_calls=tool_calls_log if tool_calls_log else None,
    )
    await db.touch_session(session_id)
    yield _sse({"type": "done", "message_id": msg["id"]})


@router.post("/sessions/{session_id}/chat")
async def chat(session_id: str, body: ChatRequest, request: Request) -> StreamingResponse:
    user_id: str = request.state.user["sub"]
    session = await db.get_session(session_id, user_id=user_id)
    if session is None:
        raise HTTPException(status_code=404, detail="Session not found")

    bearer_token: str | None = getattr(request.state, "token", None)

    return StreamingResponse(
        _event_generator(
            session_id,
            body.message,
            bearer_token=bearer_token,
        ),
        media_type="text/event-stream",
        headers={
            "Cache-Control": "no-cache",
            "X-Accel-Buffering": "no",
        },
    )
