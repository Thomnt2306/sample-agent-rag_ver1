from __future__ import annotations

from typing import Any

from fastapi import APIRouter, HTTPException, Request
from pydantic import BaseModel

import db

router = APIRouter(tags=["sessions"])


class SessionCreate(BaseModel):
    title: str = "New Chat"


class SessionPatch(BaseModel):
    title: str


@router.post("/sessions", status_code=201)
async def create_session(request: Request, body: SessionCreate = SessionCreate()) -> dict[str, Any]:
    user_id: str = request.state.user["sub"]
    return await db.create_session(user_id=user_id, title=body.title)


@router.get("/sessions")
async def list_sessions(request: Request) -> list[dict[str, Any]]:
    user_id: str = request.state.user["sub"]
    return await db.list_sessions(user_id=user_id)


@router.get("/sessions/{session_id}")
async def get_session(session_id: str, request: Request) -> dict[str, Any]:
    user_id: str = request.state.user["sub"]
    session = await db.get_session(session_id, user_id=user_id)
    if session is None:
        raise HTTPException(status_code=404, detail="Session not found")
    messages = await db.get_messages(session_id)
    return {**session, "messages": messages}


@router.patch("/sessions/{session_id}")
async def update_session(session_id: str, body: SessionPatch, request: Request) -> dict[str, Any]:
    user_id: str = request.state.user["sub"]
    session = await db.get_session(session_id, user_id=user_id)
    if session is None:
        raise HTTPException(status_code=404, detail="Session not found")
    updated = await db.update_session_title(session_id, body.title, user_id=user_id)
    return updated


@router.delete("/sessions/{session_id}", status_code=204)
async def delete_session(session_id: str, request: Request) -> None:
    user_id: str = request.state.user["sub"]
    session = await db.get_session(session_id, user_id=user_id)
    if session is None:
        raise HTTPException(status_code=404, detail="Session not found")
    await db.delete_session(session_id, user_id=user_id)
