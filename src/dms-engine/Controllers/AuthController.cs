using DmsEngine.Data;
using DmsEngine.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DmsEngine.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly JwtService _jwtService;
    private readonly IDbContextFactory<DmsDbContext> _ctxFactory;
    private readonly AppConfig _config;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        JwtService jwtService,
        IDbContextFactory<DmsDbContext> ctxFactory,
        AppConfig config)
    {
        _userManager = userManager;
        _jwtService = jwtService;
        _ctxFactory = ctxFactory;
        _config = config;
    }

    // POST /api/auth/login
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Username) || string.IsNullOrWhiteSpace(req.Password))
            return BadRequest(new { error = "username_and_password_required" });

        var user = await _userManager.FindByEmailAsync(req.Username)
                   ?? await _userManager.FindByNameAsync(req.Username);

        if (user is null || !user.IsActive)
            return Unauthorized(new { error = "invalid_credentials" });

        var valid = await _userManager.CheckPasswordAsync(user, req.Password);
        if (!valid)
            return Unauthorized(new { error = "invalid_credentials" });

        var roles = await _userManager.GetRolesAsync(user);
        var accessToken = _jwtService.GenerateAccessToken(user, roles);
        var refreshTokenValue = _jwtService.GenerateRefreshToken();

        await using var ctx = await _ctxFactory.CreateDbContextAsync();
        ctx.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            Token = refreshTokenValue,
            ExpiresAt = DateTime.UtcNow.AddDays(_config.Jwt.RefreshTokenExpiryDays),
            CreatedAt = DateTime.UtcNow,
        });
        await ctx.SaveChangesAsync();

        return Ok(new
        {
            access_token = accessToken,
            refresh_token = refreshTokenValue,
            expires_in = _config.Jwt.AccessTokenExpiryMinutes * 60,
            token_type = "Bearer",
        });
    }

    // POST /api/auth/refresh
    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.RefreshToken))
            return BadRequest(new { error = "refresh_token_required" });

        await using var ctx = await _ctxFactory.CreateDbContextAsync();
        var stored = await ctx.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.Token == req.RefreshToken);

        if (stored is null || !stored.IsActive)
            return Unauthorized(new { error = "invalid_refresh_token" });

        var user = await _userManager.FindByIdAsync(stored.UserId);
        if (user is null || !user.IsActive)
            return Unauthorized(new { error = "invalid_refresh_token" });

        var roles = await _userManager.GetRolesAsync(user);
        var accessToken = _jwtService.GenerateAccessToken(user, roles);

        return Ok(new
        {
            access_token = accessToken,
            expires_in = _config.Jwt.AccessTokenExpiryMinutes * 60,
            token_type = "Bearer",
        });
    }

    // GET /api/auth/me
    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                     ?? User.FindFirst("sub")?.Value;
        if (userId is null) return Unauthorized();

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null) return Unauthorized();

        var roles = await _userManager.GetRolesAsync(user);
        return Ok(new
        {
            id = user.Id,
            email = user.Email,
            name = user.DisplayName,
            username = user.UserName,
            roles,
        });
    }

    // POST /api/auth/logout
    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout([FromBody] LogoutRequest req)
    {
        if (!string.IsNullOrWhiteSpace(req.RefreshToken))
        {
            await using var ctx = await _ctxFactory.CreateDbContextAsync();
            var stored = await ctx.RefreshTokens
                .FirstOrDefaultAsync(rt => rt.Token == req.RefreshToken);
            if (stored != null && stored.RevokedAt is null)
            {
                stored.RevokedAt = DateTime.UtcNow;
                await ctx.SaveChangesAsync();
            }
        }

        return NoContent();
    }
}

public record LoginRequest(string Username, string Password);
public record RefreshRequest(string RefreshToken);
public record LogoutRequest(string? RefreshToken);
