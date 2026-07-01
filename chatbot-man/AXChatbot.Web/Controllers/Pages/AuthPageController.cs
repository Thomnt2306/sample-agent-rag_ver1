using AXChatbot.Application.DTOs;
using AXChatbot.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

namespace AXChatbot.Web.Controllers.Pages;

/// <summary>
/// Page controller for authentication flows:
/// - GET /auth/login         — show login page
/// - GET /auth/callback      — SSO callback (receive JWT from dms-engine redirect)
/// - GET /auth/logout        — clear cookies and redirect to login
/// - GET /auth/config        — return auth mode config (for login page JS)
/// - GET /auth/sso-url       — return the SSO redirect URL
/// </summary>
[Controller]
[Route("auth")]
public class AuthPageController(
    AuthService authService,
    IConfiguration config) : Controller
{
    private string DmsEngineUrl => config["Auth:DmsEngineUrl"] ?? "http://dms-engine:8080";
    private string ChatbotBaseUrl => config["Auth:ChatbotBaseUrl"] ?? "http://localhost:8081";

    /// <summary>Normalised auth mode: local | remote | sso ("direct" maps to "local").</summary>
    private string AuthMode => (config["Auth:Mode"] ?? "local").ToLowerInvariant() switch
    {
        "direct" => "local",
        var m => m
    };

    [HttpGet("login")]
    public IActionResult Login(string? returnUrl = null)
    {
        // Already authenticated — go to chat
        if (User.Identity?.IsAuthenticated == true)
            return Redirect(returnUrl ?? "/");

        ViewBag.ReturnUrl = returnUrl ?? "/";
        ViewBag.AuthMode = AuthMode;
        return View("~/Views/Auth/Login.cshtml");
    }

    /// <summary>
    /// SSO callback: dms-engine redirects here with ?token={jwt}.
    /// We validate and issue our own session cookies.
    /// </summary>
    [HttpGet("callback")]
    public async Task<IActionResult> Callback([FromQuery] string? token, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            var ssoUrl = BuildSsoUrl();
            return Redirect(ssoUrl);
        }

        var result = await authService.LoginWithExternalTokenAsync(token, ct);
        if (result is null)
            return RedirectToAction(nameof(Login), new { error = "sso_failed" });

        AppendAccessCookie(result.AccessToken, result.ExpiresIn);
        Response.Cookies.Append("refresh_token", result.RefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = false,
            SameSite = SameSiteMode.Strict,
            MaxAge = TimeSpan.FromDays(7),
            Path = "/api/auth/refresh",
        });

        return Redirect("/");
    }

    [HttpGet("logout")]
    [Authorize]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        // Revoke refresh token if stored in cookie
        var refreshToken = Request.Cookies["refresh_token"];
        if (!string.IsNullOrWhiteSpace(refreshToken))
            await authService.LogoutAsync(refreshToken, ct);

        Response.Cookies.Delete("access_token");
        Response.Cookies.Delete("refresh_token");

        if (AuthMode == "sso")
        {
            var fedLogout = $"{DmsEngineUrl}/Account/Logout"
                            + $"?redirect_uri={Uri.EscapeDataString(ChatbotBaseUrl + "/auth/login")}";
            return Redirect(fedLogout);
        }

        return RedirectToAction(nameof(Login));
    }

    [HttpGet("config")]
    public IActionResult AuthConfig()
    {
        return Ok(new
        {
            mode = AuthMode,
            sso_available = AuthMode == "sso",
        });
    }

    [HttpGet("sso-url")]
    public IActionResult SsoUrl()
    {
        return Ok(new { url = BuildSsoUrl() });
    }

    [HttpGet("access-denied")]
    public IActionResult AccessDenied()
    {
        return View("~/Views/Auth/AccessDenied.cshtml");
    }

    private string BuildSsoUrl() =>
        $"{DmsEngineUrl}/Account/Login"
        + $"?redirect_uri={Uri.EscapeDataString(ChatbotBaseUrl + "/auth/callback")}";

    private void AppendAccessCookie(string token, int expiresInSeconds)
    {
        Response.Cookies.Append("access_token", token, new CookieOptions
        {
            HttpOnly = true,
            Secure = false,
            SameSite = SameSiteMode.Strict,
            MaxAge = TimeSpan.FromSeconds(expiresInSeconds),
        });
    }
}
