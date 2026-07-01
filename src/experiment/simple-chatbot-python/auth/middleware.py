"""JWT validation middleware for FastAPI.

Reads dms_token from httpOnly cookie or Authorization: Bearer header.
Validates using PyJWT with the shared HS256 secret.
Injects decoded payload into request.state.user (or None if unauthenticated).
"""
from __future__ import annotations

import logging
import time
from typing import Any

import jwt
from fastapi import Request, Response
from fastapi.responses import JSONResponse
from starlette.middleware.base import BaseHTTPMiddleware, RequestResponseEndpoint

import config

logger = logging.getLogger(__name__)

# Paths that don't require authentication
_PUBLIC_PATHS: frozenset[str] = frozenset({
    "/auth/login",
    "/auth/callback",
    "/auth/logout",
    "/auth/config",
    "/auth/sso-url",
    "/health",
    "/login.html",
    "/auth/me",
})


def _decode_token(token: str) -> dict[str, Any] | None:
    """Validate and decode a JWT. Returns None on any failure."""
    if not config.JWT_SECRET:
        logger.warning("JWT_SECRET not configured — auth disabled")
        return None
    try:
        return jwt.decode(
            token,
            config.JWT_SECRET,
            algorithms=[config.JWT_ALGORITHM],
            # audience must match the 'aud' claim that dms-engine embeds in its JWTs.
            # PyJWT v2+ raises InvalidAudienceError if 'aud' is present but not verified.
            audience=config.JWT_AUDIENCE,
            options={"require": ["sub", "exp"]},
        )
    except jwt.ExpiredSignatureError:
        logger.exception("JWT expired")
        return None
    except jwt.InvalidTokenError as exc:
        logger.exception("Invalid JWT: %s", exc)
        return None


def _extract_token(request: Request) -> str | None:
    """Extract raw JWT string from cookie or Authorization header."""
    token = request.cookies.get(config.JWT_COOKIE_NAME)
    if token:
        return token
    auth = request.headers.get("authorization", "")
    if auth.lower().startswith("bearer "):
        return auth[7:]
    return None


class JwtAuthMiddleware(BaseHTTPMiddleware):
    """Middleware that validates JWT and injects user into request.state."""

    async def dispatch(
        self, request: Request, call_next: RequestResponseEndpoint
    ) -> Response:
        t0 = time.monotonic()
        request.state.user = None
        request.state.token = None

        token = _extract_token(request)
        if token:
            payload = _decode_token(token)
            if payload:
                request.state.user = payload
                request.state.token = token
                logger.debug(
                    "Auth: user=%s path=%s",
                    payload.get("sub", "?"), request.url.path,
                )

        # For non-API, non-public browser routes: redirect to login page
        path = request.url.path
        is_api = path.startswith("/api/")
        is_public = path in _PUBLIC_PATHS or path.startswith("/static") or path.endswith(".html") or path.endswith(".js") or path.endswith(".css") or path.endswith(".ico")

        if request.state.user is None and not is_public:
            if is_api:
                if config.AUTH_MODE == "sso":
                    login_redirect = (
                        f"{config.DMS_ENGINE_URL}/Account/Login"
                        f"?redirect_uri={config.CHATBOT_BASE_URL}/auth/callback"
                    )
                else:
                    login_redirect = f"{config.CHATBOT_BASE_URL}/login.html"
                logger.info("Unauthenticated API request to %s — returning 401", path)
                return JSONResponse(
                    status_code=401,
                    content={"error": "unauthorized", "redirect": login_redirect},
                )
            else:
                # Browser route: redirect to login
                if config.AUTH_MODE == "sso":
                    login_url = (
                        f"{config.DMS_ENGINE_URL}/Account/Login"
                        f"?redirect_uri={config.CHATBOT_BASE_URL}/auth/callback"
                    )
                else:
                    login_url = "/login.html"
                logger.info("Unauthenticated browser request to %s — redirecting to %s", path, login_url)
                from fastapi.responses import RedirectResponse as _Redirect
                return _Redirect(url=login_url, status_code=302)

        response = await call_next(request)
        elapsed = (time.monotonic() - t0) * 1000
        logger.debug("%s %s → %d (%.0fms)", request.method, path, response.status_code, elapsed)
        return response
