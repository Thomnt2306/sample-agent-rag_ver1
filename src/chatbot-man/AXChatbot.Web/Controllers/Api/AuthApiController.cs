using AXChatbot.Application.DTOs;
using AXChatbot.Application.Services;
using AXChatbot.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AXChatbot.Web.Controllers.Api;

/// <summary>REST API endpoints for authentication (login, refresh, logout).</summary>
[ApiController]
[Route("api/auth")]
public class AuthApiController(AuthService authService) : ControllerBase
{
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req, CancellationToken ct)
    {
        try
        {
            var result = await authService.LoginAsync(req, ct);
            if (result is null) return Unauthorized(new { error = "Tên đăng nhập hoặc mật khẩu không đúng" });

            //AppendAccessCookie(result.AccessToken, result.ExpiresIn);
            HttpContextExtensions.SetExternalServiceToken(HttpContext, result.ExternalAccessToken, result.ExpiresIn);
            HttpContextExtensions.SetInternalChatBotToken(HttpContext, result.AccessToken, result.ExpiresIn);
            return Ok(result);
        }
        catch (Exception ex)
        {
            // Log the exception and return a generic error message to avoid leaking details
            // about the authentication process.
            // The client can display this message to the user.
            return StatusCode(500, new { error = $"Có lỗi trong quá trình xác thực:{ex.Message}" });
        }
    }

    
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest req, CancellationToken ct)
    {
        var result = await authService.RefreshAsync(req, ct);
        if (result is null) return Unauthorized(new { error = "Invalid or expired refresh token" });

        HttpContextExtensions.SetExternalServiceToken(HttpContext, result.ExternalAccessToken, result.ExpiresIn);
        HttpContextExtensions.SetInternalChatBotToken(HttpContext, result.AccessToken, result.ExpiresIn);
        return Ok(result);
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout([FromBody] RefreshTokenRequest req, CancellationToken ct)
    {
        await authService.LogoutAsync(req.RefreshToken, ct);
        Response.Cookies.Delete("access_token");
        return Ok(new { message = "Logged out" });
    }

    
}
