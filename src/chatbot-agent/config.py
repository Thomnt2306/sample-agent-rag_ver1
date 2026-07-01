from __future__ import annotations

import os

from dotenv import load_dotenv

load_dotenv()

# ── Logging ───────────────────────────────────────────────────────────────────
LOG_LEVEL: str = os.environ.get("LOG_LEVEL", "INFO")

# ── MCP server ────────────────────────────────────────────────────────────────
MCP_SERVER_URL: str = os.environ.get("MCP_SERVER_URL", "http://127.0.0.1:8011/mcp")


# ── Server ────────────────────────────────────────────────────────────────────
HOST: str = os.environ.get("HOST", "0.0.0.0")
PORT: int = int(os.environ.get("PORT", "8082"))
