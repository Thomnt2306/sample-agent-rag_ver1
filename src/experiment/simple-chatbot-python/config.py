from __future__ import annotations

import os

from dotenv import load_dotenv

load_dotenv()

# debug log level (default INFO, set to DEBUG for more verbose output)
LOG_LEVEL: str = os.environ.get("LOG_LEVEL", "INFO")

# ── LLM provider — Ollama or LM Studio (OpenAI-compatible) ───────────────────
LLM_BASE_URL: str = os.environ.get("LLM_BASE_URL", "http://localhost:11434/v1")
LLM_API_KEY: str = os.environ.get("LLM_API_KEY", "ollama")  # placeholder for local
LLM_MODEL: str = os.environ.get("LLM_MODEL", "qwen2.5:7b")
LLM_MAX_TOKENS: int = int(os.environ.get("LLM_MAX_TOKENS", "2048"))
LLM_TEMPERATURE: float = float(os.environ.get("LLM_TEMPERATURE", "0.3"))
LLM_HISTORY_LIMIT: int = int(os.environ.get("LLM_HISTORY_LIMIT", "20"))
_stream_chunk_timeout_raw = os.environ.get("LLM_STREAM_CHUNK_TIMEOUT_S", "0")
LLM_STREAM_CHUNK_TIMEOUT: float | None = float(_stream_chunk_timeout_raw) if _stream_chunk_timeout_raw and float(_stream_chunk_timeout_raw) > 0 else None

# ── MCP server ────────────────────────────────────────────────────────────────
MCP_SERVER_URL: str = os.environ.get("MCP_SERVER_URL", "http://127.0.0.1:8011/mcp")

# ── SQLite ────────────────────────────────────────────────────────────────────
DB_PATH: str = os.environ.get("DB_PATH", "data/chatbot.db")

# ── Agent safety ──────────────────────────────────────────────────────────────
AGENT_MAX_ITERATIONS: int = int(os.environ.get("AGENT_MAX_ITERATIONS", "10"))

# ── Server ────────────────────────────────────────────────────────────────────
HOST: str = os.environ.get("HOST", "0.0.0.0")
PORT: int = int(os.environ.get("PORT", "8020"))

# ── Auth / JWT ────────────────────────────────────────────────────────────────
AUTH_MODE: str = os.environ.get("AUTH_MODE", "direct")  # "direct" | "sso"
JWT_SECRET: str = os.environ.get("JWT_SECRET", "")
JWT_ALGORITHM: str = os.environ.get("JWT_ALGORITHM", "HS256")
JWT_AUDIENCE: str = os.environ.get("JWT_AUDIENCE", "dms-clients")
JWT_COOKIE_NAME: str = os.environ.get("JWT_COOKIE_NAME", "dms_token")
# URL used for backend API calls and browser login redirects
DMS_ENGINE_URL: str = os.environ.get("DMS_ENGINE_URL", "http://dms-engine:8080")
# Browser-accessible chatbot URL — used as SSO callback origin
CHATBOT_BASE_URL: str = os.environ.get("CHATBOT_BASE_URL", "http://localhost:8020")

# ── Langfuse Observability ────────────────────────────────────────────────────
LANGFUSE_ENABLED: bool = os.environ.get("LANGFUSE_ENABLED", "false").lower() == "true"
LANGFUSE_HOST: str = os.environ.get("LANGFUSE_HOST", "http://localhost:3000")
LANGFUSE_PUBLIC_KEY: str = os.environ.get("LANGFUSE_PUBLIC_KEY", "")
LANGFUSE_SECRET_KEY: str = os.environ.get("LANGFUSE_SECRET_KEY", "")

# Lazy-initialized singleton Langfuse client (set on first call to get_langfuse_handler)
_langfuse_client: object = None


def get_langfuse_handler(session_id: str):  # noqa: ANN001, ANN201
    """Return a Langfuse v4 CallbackHandler for the given session, or None if disabled/unconfigured."""
    global _langfuse_client
    if not LANGFUSE_ENABLED or not LANGFUSE_PUBLIC_KEY or not LANGFUSE_SECRET_KEY:
        return None
    try:
        from langfuse import Langfuse  # lazy import — avoids hard dep at startup
        from langfuse.langchain import CallbackHandler
        # Initialize global Langfuse client once
        if _langfuse_client is None:
            _langfuse_client = Langfuse(
                public_key=LANGFUSE_PUBLIC_KEY,
                secret_key=LANGFUSE_SECRET_KEY,
                host=LANGFUSE_HOST,
            )
        # v4: CallbackHandler reads config from the global client — no constructor args needed
        return CallbackHandler()
    except Exception as e:
        import logging as _logging
        _logging.getLogger(__name__).warning(
            "Failed to initialize Langfuse handler: %s", e, exc_info=True
        )
        return None


def get_langfuse_client():
    """Return the global Langfuse client instance."""
    global _langfuse_client
    return _langfuse_client
