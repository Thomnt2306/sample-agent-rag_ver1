"""Auth router — SSO callback, direct login, logout."""
from __future__ import annotations

import logging

import httpx
from fastapi import APIRouter, Request
from fastapi.responses import JSONResponse, RedirectResponse, Response
from pydantic import BaseModel

import config

logger = logging.getLogger(__name__)
router = APIRouter(prefix="/auth", tags=["auth"])


class DirectLoginRequest(BaseModel):
    username: str
    password: str


@router.post("/login")
async def direct_login(body: DirectLoginRequest, request: Request) -> Response:
    """Direct login: validate credentials via dms-engine API, set httpOnly cookie.

    Used when AUTH_MODE = 'direct' (default).
    The browser submits username/password; we call POST /api/auth/login on
    dms-engine, receive the JWT, and set it as a cookie.
    """
    logger.info("direct_login: username=%s", body.username)
    try:
        async with httpx.AsyncClient(base_url=config.DMS_ENGINE_URL, timeout=10.0) as client:
            resp = await client.post(
                "/api/auth/login",
                json={"username": body.username, "password": body.password},
            )
    except httpx.ConnectError:
        logger.error("direct_login: cannot connect to DMS Engine at %s", config.DMS_ENGINE_URL)
        return JSONResponse(
            status_code=503,
            content={"error": "service_unavailable", "message": "Không thể kết nối đến DMS Engine"},
        )

    if resp.status_code == 401:
        logger.warning("direct_login: invalid credentials for username=%s", body.username)
        return JSONResponse(
            status_code=401,
            content={"error": "invalid_credentials", "message": "Email hoặc mật khẩu không đúng"},
        )

    if not resp.is_success:
        logger.error("direct_login: dms-engine returned %d", resp.status_code)
        return JSONResponse(
            status_code=resp.status_code,
            content={"error": "login_failed", "message": "Đăng nhập thất bại"},
        )

    data = resp.json()
    token = data.get("access_token")
    expires_in = data.get("expires_in", 3600)

    logger.info("direct_login: success for username=%s", body.username)

    response = JSONResponse(content={"ok": True})
    response.set_cookie(
        key=config.JWT_COOKIE_NAME,
        value=token,
        path="/",
        httponly=True,
        samesite="lax",
        secure=False,   # set True in production (HTTPS)
        max_age=expires_in,
    )
    return response


@router.get("/callback")
async def auth_callback(request: Request, token: str | None = None) -> Response:
    """SSO callback: receive JWT from dms-engine redirect, set httpOnly cookie, go home."""
    if not token:
        login_url = (
            f"{config.DMS_ENGINE_URL}/Account/Login"
            f"?redirect_uri={config.CHATBOT_BASE_URL}/auth/callback"
        )
        logger.info("auth_callback: no token — redirecting to login %s", login_url)
        return RedirectResponse(url=login_url, status_code=302)

    logger.info("auth_callback: received token, setting cookie and redirecting to /")
    response = RedirectResponse(url="/", status_code=302)
    response.set_cookie(
        key=config.JWT_COOKIE_NAME,
        value=token,
        path="/",
        httponly=True,
        samesite="lax",
        secure=False,
        max_age=3600,
    )
    return response


@router.post("/logout")
async def logout(request: Request) -> Response:
    """Clear the dms_token cookie and redirect to login."""
    user = getattr(request.state, "user", None)
    logger.info("logout: user=%s", user.get("sub", "?") if user else "anonymous")

    if config.AUTH_MODE == "sso":
        # SSO mode: redirect the browser to dms-engine's federated logout endpoint so the
        # server-side dms_session cookie is destroyed there too.  Without this, the dms-engine
        # session stays alive and OnGetAsync would silently re-issue a JWT on the next SSO
        # attempt, bypassing the login form entirely.
        redirect_url = (
            f"{config.DMS_ENGINE_URL}/Account/Logout"
            f"?redirect_uri={config.CHATBOT_BASE_URL}/login.html"
        )
    else:
        redirect_url = "/login.html"

    response = RedirectResponse(url=redirect_url, status_code=302)
    response.delete_cookie(config.JWT_COOKIE_NAME)
    return response


@router.get("/me")
async def auth_me(request: Request) -> Response:
    """Return the currently authenticated user from cookie/header JWT."""
    user = getattr(request.state, "user", None)
    if not user:
        login_redirect = (
            f"{config.DMS_ENGINE_URL}/Account/Login"
            f"?redirect_uri={config.CHATBOT_BASE_URL}/auth/callback"
            if config.AUTH_MODE == "sso"
            else "/login.html"
        )
        return JSONResponse(
            status_code=401,
            content={"error": "not_authenticated", "redirect": login_redirect},
        )
    return JSONResponse(content={"user": user})


@router.get("/config")
async def auth_config() -> Response:
    """Return auth configuration visible to the login page."""
    return JSONResponse(content={
        "mode": config.AUTH_MODE,
        "sso_available": config.AUTH_MODE == "sso" or True,  # always offer SSO as option
    })


@router.get("/sso-url")
async def auth_sso_url() -> Response:
    """Return the SSO login URL so the browser can redirect."""
    url = (
        f"{config.DMS_ENGINE_URL}/Account/Login"
        f"?redirect_uri={config.CHATBOT_BASE_URL}/auth/callback"
    )
    return JSONResponse(content={"url": url})
