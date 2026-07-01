from __future__ import annotations

import aiosqlite

from config import DB_PATH

CREATE_SESSIONS = """
CREATE TABLE IF NOT EXISTS sessions (
    id         TEXT PRIMARY KEY,
    title      TEXT NOT NULL,
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL,
    user_id    TEXT NOT NULL DEFAULT 'anonymous'
);
"""

CREATE_MESSAGES = """
CREATE TABLE IF NOT EXISTS messages (
    id         TEXT PRIMARY KEY,
    session_id TEXT NOT NULL REFERENCES sessions(id) ON DELETE CASCADE,
    role       TEXT NOT NULL CHECK(role IN ('user', 'assistant', 'tool')),
    content    TEXT NOT NULL,
    tool_calls TEXT,
    tool_name  TEXT,
    created_at TEXT NOT NULL
);
"""

CREATE_INDEX_MESSAGES = """
CREATE INDEX IF NOT EXISTS idx_messages_session
    ON messages(session_id, created_at);
"""

CREATE_LLM_CONFIGS = """
CREATE TABLE IF NOT EXISTS llm_configs (
    id         TEXT PRIMARY KEY,
    name       TEXT NOT NULL,
    base_url   TEXT NOT NULL,
    api_key    TEXT NOT NULL,
    model_name TEXT NOT NULL,
    is_active  INTEGER NOT NULL DEFAULT 0,
    created_at TEXT NOT NULL,
    updated_at TEXT NOT NULL
);
"""


async def run_migrations(db: aiosqlite.Connection) -> None:
    """Apply incremental schema migrations idempotently."""
    # Migration: add user_id to sessions (idempotent — ignore if column exists)
    try:
        await db.execute(
            "ALTER TABLE sessions ADD COLUMN user_id TEXT NOT NULL DEFAULT 'anonymous'"
        )
    except Exception:
        pass  # Column already exists

    await db.execute(
        "CREATE INDEX IF NOT EXISTS idx_sessions_user ON sessions(user_id)"
    )


async def init_db() -> None:
    """Create tables if they do not exist. Called once at application startup."""
    import os
    os.makedirs(os.path.dirname(DB_PATH) if os.path.dirname(DB_PATH) else ".", exist_ok=True)
    async with aiosqlite.connect(DB_PATH) as db:
        await db.execute("PRAGMA foreign_keys = ON;")
        await db.execute(CREATE_SESSIONS)
        await db.execute(CREATE_MESSAGES)
        await db.execute(CREATE_INDEX_MESSAGES)
        await db.execute(CREATE_LLM_CONFIGS)
        await run_migrations(db)
        await db.commit()
