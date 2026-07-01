from __future__ import annotations

import os
from dotenv import load_dotenv

load_dotenv()

# DMS Engine base URL — override with DMS_ENGINE_URL env var
DMS_ENGINE_URL: str = os.environ.get("DMS_ENGINE_URL", "http://dms-engine:8080")

# Service-level bearer token for MCP→DMS auth (optional; used as fallback when
# no per-user Bearer token is available in the MCP HTTP request).
DMS_SERVICE_TOKEN: str | None = os.environ.get("DMS_SERVICE_TOKEN")

# HTTP port for Streamable-HTTP transport
MCP_PORT: int = int(os.environ.get("MCP_PORT", "8011"))

# Server metadata
SERVER_NAME = "dms-mcp"
SERVER_DESCRIPTION = (
    "DMS MCP Server — exposes DMS Engine document management as MCP tools, prompts, "
    "and resources for AI agents."
)
