"""Unit tests for Langfuse observability integration — simple-chatbot-python."""
from __future__ import annotations

import os
import sys
from unittest.mock import AsyncMock, MagicMock, patch

import pytest

# Allow importing from src/experiment/simple-chatbot-python without installing
sys.path.insert(
    0,
    os.path.join(os.path.dirname(__file__), "..", "..", "src", "experiment", "simple-chatbot-python"),
)


class TestGetLangfuseHandler:
    """Tests for config.get_langfuse_handler() — graceful disable logic."""

    def test_returns_none_when_disabled(self, monkeypatch):
        """LANGFUSE_ENABLED=false → handler is None regardless of keys."""
        monkeypatch.setenv("LANGFUSE_ENABLED", "false")
        monkeypatch.setenv("LANGFUSE_PUBLIC_KEY", "lf-pk-test")
        monkeypatch.setenv("LANGFUSE_SECRET_KEY", "lf-sk-test")

        # Re-import to pick up patched env (module-level constants)
        import importlib
        import config as cfg
        importlib.reload(cfg)

        result = cfg.get_langfuse_handler("session-123")
        assert result is None

    def test_returns_none_when_public_key_empty(self, monkeypatch):
        """Handler is None when LANGFUSE_PUBLIC_KEY not provided."""
        monkeypatch.setenv("LANGFUSE_ENABLED", "true")
        monkeypatch.setenv("LANGFUSE_PUBLIC_KEY", "")
        monkeypatch.setenv("LANGFUSE_SECRET_KEY", "lf-sk-test")

        import importlib
        import config as cfg
        importlib.reload(cfg)

        result = cfg.get_langfuse_handler("session-123")
        assert result is None

    def test_returns_none_when_secret_key_empty(self, monkeypatch):
        """Handler is None when LANGFUSE_SECRET_KEY not provided."""
        monkeypatch.setenv("LANGFUSE_ENABLED", "true")
        monkeypatch.setenv("LANGFUSE_PUBLIC_KEY", "lf-pk-test")
        monkeypatch.setenv("LANGFUSE_SECRET_KEY", "")

        import importlib
        import config as cfg
        importlib.reload(cfg)

        result = cfg.get_langfuse_handler("session-123")
        assert result is None

    def test_returns_none_when_import_fails(self, monkeypatch):
        """If langfuse package is not installed, handler returns None instead of raising."""
        monkeypatch.setenv("LANGFUSE_ENABLED", "true")
        monkeypatch.setenv("LANGFUSE_PUBLIC_KEY", "lf-pk-test")
        monkeypatch.setenv("LANGFUSE_SECRET_KEY", "lf-sk-test")

        import importlib
        import config as cfg
        importlib.reload(cfg)
        # Reset the singleton so get_langfuse_handler tries to import again
        cfg._langfuse_client = None

        original_import = __builtins__.__import__ if hasattr(__builtins__, "__import__") else __import__

        def _blocked_import(name, *args, **kwargs):
            if name.startswith("langfuse"):
                raise ImportError("langfuse not installed")
            return original_import(name, *args, **kwargs)

        with patch("builtins.__import__", side_effect=_blocked_import):
            result = cfg.get_langfuse_handler("session-abc")
        assert result is None

    def test_returns_handler_when_fully_configured(self, monkeypatch):
        """When enabled and keys present, a CallbackHandler instance is returned."""
        monkeypatch.setenv("LANGFUSE_ENABLED", "true")
        monkeypatch.setenv("LANGFUSE_PUBLIC_KEY", "lf-pk-test")
        monkeypatch.setenv("LANGFUSE_SECRET_KEY", "lf-sk-test")
        monkeypatch.setenv("LANGFUSE_HOST", "http://localhost:3000")

        import importlib
        import config as cfg
        importlib.reload(cfg)

        mock_handler = MagicMock()
        mock_handler_cls = MagicMock(return_value=mock_handler)
        mock_langfuse_cls = MagicMock()

        mock_langfuse_module = MagicMock(Langfuse=mock_langfuse_cls)
        mock_callback_module = MagicMock(CallbackHandler=mock_handler_cls)

        with patch.dict("sys.modules", {
            "langfuse": mock_langfuse_module,
            "langfuse.langchain": mock_callback_module,
        }):
            result = cfg.get_langfuse_handler("session-xyz")

        assert result is mock_handler
        # CallbackHandler() is called without params in v4 — reads env via global client
        mock_handler_cls.assert_called_once_with()


class TestStreamAgentEventsGracefulDegradation:
    """Tests for agent/graph.py stream_agent_events() when Langfuse is disabled."""

    @pytest.mark.anyio
    async def test_no_exception_when_handler_is_none(self):
        """stream_agent_events() runs normally when get_langfuse_handler returns None."""
        import importlib

        # Patch config to return None handler
        import config as cfg
        importlib.reload(cfg)

        token_event = {
            "event": "on_chat_model_stream",
            "data": {"chunk": MagicMock(content="Hello")},
        }
        full_content_marker = {
            "event": "on_chain_end",
            "data": {},
        }

        mock_graph = MagicMock()
        # astream_events yields token event then stops
        mock_graph.astream_events = MagicMock(return_value=_async_iter([token_event]))

        with (
            patch("agent.graph.get_graph", return_value=mock_graph),
            patch("agent.graph.app_config") as mock_cfg,
        ):
            mock_cfg.AGENT_MAX_ITERATIONS = 10
            mock_cfg.get_langfuse_handler = MagicMock(return_value=None)

            from agent.graph import stream_agent_events
            from langchain_core.messages import HumanMessage

            events = []
            async for event in stream_agent_events([HumanMessage(content="Hi")], "sess-1"):
                events.append(event)

        token_events = [e for e in events if e.get("type") == "token"]
        assert len(token_events) == 1
        assert token_events[0]["content"] == "Hello"


async def _async_iter(items):
    """Helper: async generator from a list."""
    for item in items:
        yield item
