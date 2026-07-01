from __future__ import annotations

import json
import uuid
from datetime import datetime, timezone
from typing import Any

import aiosqlite

from config import DB_PATH


def _now() -> str:
    return datetime.now(timezone.utc).isoformat()


def _uuid() -> str:
    return str(uuid.uuid4())


# ---------------------------------------------------------------------------
# Sessions
# ---------------------------------------------------------------------------

async def create_session(user_id: str, title: str = "New Chat") -> dict[str, Any]:
    now = _now()
    session_id = _uuid()
    async with aiosqlite.connect(DB_PATH) as db:
        await db.execute(
            "INSERT INTO sessions (id, title, created_at, updated_at, user_id) VALUES (?, ?, ?, ?, ?)",
            (session_id, title, now, now, user_id),
        )
        await db.commit()
    return {"id": session_id, "title": title, "created_at": now, "updated_at": now}


async def list_sessions(user_id: str) -> list[dict[str, Any]]:
    async with aiosqlite.connect(DB_PATH) as db:
        db.row_factory = aiosqlite.Row
        async with db.execute(
            "SELECT id, title, created_at, updated_at FROM sessions WHERE user_id = ? ORDER BY updated_at DESC",
            (user_id,),
        ) as cursor:
            rows = await cursor.fetchall()
    return [dict(row) for row in rows]


async def get_session(session_id: str, user_id: str | None = None) -> dict[str, Any] | None:
    async with aiosqlite.connect(DB_PATH) as db:
        db.row_factory = aiosqlite.Row
        if user_id is not None:
            async with db.execute(
                "SELECT id, title, created_at, updated_at FROM sessions WHERE id = ? AND user_id = ?",
                (session_id, user_id),
            ) as cursor:
                row = await cursor.fetchone()
        else:
            async with db.execute(
                "SELECT id, title, created_at, updated_at FROM sessions WHERE id = ?",
                (session_id,),
            ) as cursor:
                row = await cursor.fetchone()
    if row is None:
        return None
    return dict(row)


async def update_session_title(session_id: str, title: str, user_id: str | None = None) -> dict[str, Any] | None:
    now = _now()
    async with aiosqlite.connect(DB_PATH) as db:
        if user_id is not None:
            await db.execute(
                "UPDATE sessions SET title = ?, updated_at = ? WHERE id = ? AND user_id = ?",
                (title, now, session_id, user_id),
            )
        else:
            await db.execute(
                "UPDATE sessions SET title = ?, updated_at = ? WHERE id = ?",
                (title, now, session_id),
            )
        await db.commit()
    return await get_session(session_id, user_id)


async def touch_session(session_id: str, user_id: str | None = None) -> None:
    """Update updated_at timestamp without changing title."""
    now = _now()
    async with aiosqlite.connect(DB_PATH) as db:
        if user_id is not None:
            await db.execute(
                "UPDATE sessions SET updated_at = ? WHERE id = ? AND user_id = ?",
                (now, session_id, user_id),
            )
        else:
            await db.execute(
                "UPDATE sessions SET updated_at = ? WHERE id = ?",
                (now, session_id),
            )
        await db.commit()


async def delete_session(session_id: str, user_id: str | None = None) -> bool:
    async with aiosqlite.connect(DB_PATH) as db:
        await db.execute("PRAGMA foreign_keys = ON;")
        if user_id is not None:
            cursor = await db.execute(
                "DELETE FROM sessions WHERE id = ? AND user_id = ?", (session_id, user_id)
            )
        else:
            cursor = await db.execute(
                "DELETE FROM sessions WHERE id = ?", (session_id,)
            )
        await db.commit()
        return cursor.rowcount > 0


# ---------------------------------------------------------------------------
# Messages
# ---------------------------------------------------------------------------

async def add_message(
    session_id: str,
    role: str,
    content: str,
    tool_calls: list[dict] | None = None,
    tool_name: str | None = None,
) -> dict[str, Any]:
    now = _now()
    msg_id = _uuid()
    tool_calls_json = json.dumps(tool_calls) if tool_calls else None
    async with aiosqlite.connect(DB_PATH) as db:
        await db.execute(
            "INSERT INTO messages (id, session_id, role, content, tool_calls, tool_name, created_at) "
            "VALUES (?, ?, ?, ?, ?, ?, ?)",
            (msg_id, session_id, role, content, tool_calls_json, tool_name, now),
        )
        await db.commit()
    return {
        "id": msg_id,
        "session_id": session_id,
        "role": role,
        "content": content,
        "tool_calls": tool_calls,
        "tool_name": tool_name,
        "created_at": now,
    }


async def get_messages(session_id: str) -> list[dict[str, Any]]:
    async with aiosqlite.connect(DB_PATH) as db:
        db.row_factory = aiosqlite.Row
        async with db.execute(
            "SELECT id, session_id, role, content, tool_calls, tool_name, created_at "
            "FROM messages WHERE session_id = ? ORDER BY created_at ASC",
            (session_id,),
        ) as cursor:
            rows = await cursor.fetchall()
    result = []
    for row in rows:
        d = dict(row)
        if d["tool_calls"]:
            d["tool_calls"] = json.loads(d["tool_calls"])
        result.append(d)
    return result


# ---------------------------------------------------------------------------
# LLM Configs
# ---------------------------------------------------------------------------

def _mask_api_key(key: str) -> str:
    """Return masked key showing only last 4 chars."""
    if len(key) <= 4:
        return "****"
    return "****" + key[-4:]


def _llm_config_row_to_dict(row: aiosqlite.Row, mask_key: bool = True) -> dict[str, Any]:
    d = dict(row)
    if mask_key:
        d["api_key"] = _mask_api_key(d["api_key"])
    d["is_active"] = bool(d["is_active"])
    return d


async def seed_llm_config_from_env() -> None:
    """Seed one LLM config from env vars if the table is empty."""
    import config as _cfg
    async with aiosqlite.connect(DB_PATH) as db:
        async with db.execute("SELECT COUNT(*) FROM llm_configs") as cursor:
            row = await cursor.fetchone()
        if row and row[0] > 0:
            return
        now = _now()
        await db.execute(
            "INSERT INTO llm_configs (id, name, base_url, api_key, model_name, is_active, created_at, updated_at) "
            "VALUES (?, ?, ?, ?, ?, 1, ?, ?)",
            (_uuid(), "Default (from env)", _cfg.LLM_BASE_URL, _cfg.LLM_API_KEY, _cfg.LLM_MODEL, now, now),
        )
        await db.commit()


async def create_llm_config(
    name: str, base_url: str, api_key: str, model_name: str
) -> dict[str, Any]:
    now = _now()
    config_id = _uuid()
    async with aiosqlite.connect(DB_PATH) as db:
        await db.execute(
            "INSERT INTO llm_configs (id, name, base_url, api_key, model_name, is_active, created_at, updated_at) "
            "VALUES (?, ?, ?, ?, ?, 0, ?, ?)",
            (config_id, name, base_url, api_key, model_name, now, now),
        )
        await db.commit()
    return await get_llm_config(config_id, mask_key=False)  # type: ignore[return-value]


async def list_llm_configs() -> list[dict[str, Any]]:
    async with aiosqlite.connect(DB_PATH) as db:
        db.row_factory = aiosqlite.Row
        async with db.execute(
            "SELECT * FROM llm_configs ORDER BY created_at ASC"
        ) as cursor:
            rows = await cursor.fetchall()
    return [_llm_config_row_to_dict(r) for r in rows]


async def get_llm_config(config_id: str, mask_key: bool = True) -> dict[str, Any] | None:
    async with aiosqlite.connect(DB_PATH) as db:
        db.row_factory = aiosqlite.Row
        async with db.execute(
            "SELECT * FROM llm_configs WHERE id = ?", (config_id,)
        ) as cursor:
            row = await cursor.fetchone()
    if row is None:
        return None
    return _llm_config_row_to_dict(row, mask_key=mask_key)


async def update_llm_config(
    config_id: str,
    name: str | None = None,
    base_url: str | None = None,
    api_key: str | None = None,
    model_name: str | None = None,
) -> dict[str, Any] | None:
    existing = await get_llm_config(config_id, mask_key=False)
    if existing is None:
        return None
    now = _now()
    new_name = name if name is not None else existing["name"]
    new_url = base_url if base_url is not None else existing["base_url"]
    new_key = api_key if api_key is not None else existing["api_key"]
    new_model = model_name if model_name is not None else existing["model_name"]
    async with aiosqlite.connect(DB_PATH) as db:
        await db.execute(
            "UPDATE llm_configs SET name=?, base_url=?, api_key=?, model_name=?, updated_at=? WHERE id=?",
            (new_name, new_url, new_key, new_model, now, config_id),
        )
        await db.commit()
    return await get_llm_config(config_id)


async def delete_llm_config(config_id: str) -> bool:
    async with aiosqlite.connect(DB_PATH) as db:
        cursor = await db.execute(
            "DELETE FROM llm_configs WHERE id = ?", (config_id,)
        )
        await db.commit()
        return cursor.rowcount > 0


async def set_active_llm_config(config_id: str) -> dict[str, Any] | None:
    """Deactivate all configs, then activate the given one. Returns the activated config."""
    async with aiosqlite.connect(DB_PATH) as db:
        await db.execute("UPDATE llm_configs SET is_active = 0")
        await db.execute(
            "UPDATE llm_configs SET is_active = 1, updated_at = ? WHERE id = ?",
            (_now(), config_id),
        )
        await db.commit()
    return await get_llm_config(config_id)


async def get_active_llm_config() -> dict[str, Any] | None:
    """Return the active LLM config (unmasked for internal use), or None."""
    async with aiosqlite.connect(DB_PATH) as db:
        db.row_factory = aiosqlite.Row
        async with db.execute(
            "SELECT * FROM llm_configs WHERE is_active = 1 LIMIT 1"
        ) as cursor:
            row = await cursor.fetchone()
    if row is None:
        return None
    return _llm_config_row_to_dict(row, mask_key=False)
