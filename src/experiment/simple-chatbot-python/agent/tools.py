from __future__ import annotations

import logging
from typing import Any

from langchain_mcp_adapters.client import MultiServerMCPClient

import config

logger = logging.getLogger(__name__)

_cached_tools: list[Any] | None = None
_mcp_client: MultiServerMCPClient | None = None


def _build_client(bearer_token: str | None = None) -> MultiServerMCPClient:
    """Build MCP client, forwarding user Bearer token to dms-mcp if available."""
    headers: dict[str, str] = {}
    if bearer_token:
        headers["Authorization"] = f"Bearer {bearer_token}"

    return MultiServerMCPClient(
        {
            "dms": {
                "url": config.MCP_SERVER_URL,
                "transport": "streamable_http",
                "timeout": 30,  # seconds — prevent infinite hang
                "headers": headers,
            }
        }
    )


async def load_mcp_tools(bearer_token: str | None = None) -> list[Any]:
    """Load MCP tools from dms-mcp server, forwarding the user Bearer token."""
    global _cached_tools, _mcp_client
    _mcp_client = _build_client(bearer_token)
    tools = await _mcp_client.get_tools()
    _cached_tools = tools
    logger.info("Loaded %d MCP tools from %s", len(tools), config.MCP_SERVER_URL)
    return tools


async def get_tools(bearer_token: str | None = None) -> list[Any]:
    """Return tools, loading lazily if not yet loaded.

    When bearer_token is provided, it builds a per-request client so the
    user's identity is forwarded through dms-mcp to dms-engine.
    """
    if bearer_token:
        # Per-request: always build a fresh client with the user's token
        client = _build_client(bearer_token)
        return await client.get_tools()

    global _cached_tools
    if _cached_tools is None:
        await load_mcp_tools()
    return _cached_tools  # type: ignore[return-value]
