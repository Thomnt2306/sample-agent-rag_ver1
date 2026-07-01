from __future__ import annotations

# set version for this project
version = "1.0.0"

"""dms-mcp — FastMCP server entry point.

Usage
-----
# stdio transport (default — for VS Code / local dev):
    python main.py

# Streamable-HTTP transport (for Docker / remote clients):
    python main.py --transport streamable-http

Environment variables
---------------------
DMS_ENGINE_URL  URL of the DMS Engine REST API.
                Default: http://dms-engine:8080
MCP_PORT        Port for Streamable-HTTP transport.
                Default: 8011
"""

import argparse
import logging
import sys

from fastmcp import FastMCP

from config import MCP_PORT, SERVER_DESCRIPTION, SERVER_NAME, DMS_ENGINE_URL
import tools.documents as tools_documents
import tools.workflow as tools_workflow
import tools.stats as tools_stats
import tools.dmsengine as tools_dmsengine

logging.basicConfig(
        level=logging.INFO,
        format="%(asctime)s [%(levelname)-8s] %(name)s — %(message)s",
        datefmt="%Y-%m-%dT%H:%M:%S",
        stream=sys.stderr,  # stdio transport uses stdout; keep logs on stderr
    )

logger = logging.getLogger(__name__)


def create_server() -> FastMCP:
    """Build and return the configured FastMCP server."""
    # Configure logging once at server creation time
   
    logger.info("Creating DMS MCP server: %s  | version=%s | DMS_ENGINE_URL=%s", SERVER_NAME, version, DMS_ENGINE_URL)

    mcp = FastMCP(name=SERVER_NAME, instructions=SERVER_DESCRIPTION)

    # Register all tools
    tools_dmsengine.register(mcp)
    tools_documents.register(mcp)
    tools_workflow.register(mcp)
    tools_stats.register(mcp)
    return mcp


def main() -> None:
    parser = argparse.ArgumentParser(description="DMS MCP Server")
    parser.add_argument(
        "--transport",
        choices=["stdio", "streamable-http"],
        default="streamable-http",
        help="MCP transport to use (default: streamable-http)",
    )
    args = parser.parse_args()

    mcp = create_server()

    if args.transport == "stdio":
        logger.info("Starting DMS MCP server with stdio transport")
        mcp.run(transport="stdio")
    else:
        logger.info("Starting DMS MCP server on HTTP port %d", MCP_PORT)
        mcp.run(transport="streamable-http", host="0.0.0.0", port=MCP_PORT)


if __name__ == "__main__":
    main()
