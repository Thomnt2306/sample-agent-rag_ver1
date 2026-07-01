from __future__ import annotations

from datetime import datetime, timezone
from typing import Any

from fastmcp import Context, FastMCP

import client as dms_client
from client import DmsApiError
from tools._auth import get_bearer_token


def register(mcp: FastMCP) -> None:
    """Register DMS common tools onto the MCP server instance."""

    @mcp.tool(
        name="get_dms_url",
        annotations={
            "readOnlyHint": True,
            "destructiveHint": False,
            "idempotentHint": True,
        }
    )
    def get_dms_url() -> str:
        """Lấy địa chỉ URL của ứng dụng DMS. Bạn có thể dùng URL này để truy cập ứng dụng web DMS.

        Returns:
            The URL of the DMS application.
        """
        import config
        return config.DMS_ENGINE_URL

