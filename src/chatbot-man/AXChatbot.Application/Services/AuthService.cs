using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AXChatbot.Application.DTOs;
using AXChatbot.Domain.Entities;
using AXChatbot.Domain.Enums;
using AXChatbot.Domain.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Logging;
using Microsoft.IdentityModel.Tokens;

namespace AXChatbot.Application.Services;

public class AuthService(
    IUserRepository userRepo,
    IRefreshTokenRepository tokenRepo,
    IConfiguration config,
    IDmsAuthClient dmsAuthClient,
    ILogger<AuthService> logger)
{
    private const int AccessTokenMinutes = 60;
    private const int RefreshTokenDays = 7;

    /// <summary>Auth mode: local | remote | sso (direct maps to local for backward compat).</summary>
    private string AuthMode => (config["Auth:Mode"] ?? "local").ToLowerInvariant() switch
    {
        "direct" => "local",
        var m => m
    };

    /// <summary>
    /// Login entry point. Delegates to local DB or remote DMS Engine based on Auth:Mode.
    /// </summary>
    public Task<LoginResponse?> LoginAsync(LoginRequest req, CancellationToken ct = default) =>
        req.mode.ToLowerInvariant() switch
        {
            "remote" => LoginWithRemoteAsync(req, ct),
            _ => LoginLocalAsync(req, ct),
        };

    /// <summary>Local mode: look up by username or email, verify BCrypt password.</summary>
    private async Task<LoginResponse?> LoginLocalAsync(LoginRequest req, CancellationToken ct)
    {
        var user = await userRepo.GetByUsernameAsync(req.Username, ct);
        if (user is null || !user.IsActive) return null;
        if (!BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash)) return null;

        var access = GenerateAccessToken(user);
        var refresh = await CreateRefreshTokenAsync(user.Id, ct);
        return new LoginResponse(access,string.Empty, refresh.Token, AccessTokenMinutes * 60);
    }

    /// <summary>
    /// Remote mode: forward credentials to DMS Engine /api/auth/login,
    /// validate the returned JWT, then find or provision a local account.
    /// </summary>
    private async Task<LoginResponse?> LoginWithRemoteAsync(LoginRequest req, CancellationToken ct)
    {
        var token = await dmsAuthClient.GetAccessTokenAsync(req.Username, req.Password, ct);
        if (token is null) return null;
        return await LoginWithExternalTokenAsync(token, ct);
    }

    /// <summary>
    /// SSO / Remote path: validate an externally-issued JWT (dms-engine),
    /// then find or auto-provision a local account.
    /// </summary>
    public async Task<LoginResponse?> LoginWithExternalTokenAsync(string externalJwt, CancellationToken ct = default)
    {
        var rawKey = config["Jwt:Secret"]
                     ?? throw new InvalidOperationException("No JWT signing key configured");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(rawKey));

        ClaimsPrincipal principal;
        try
        {
            IdentityModelEventSource.ShowPII = true;
        var handler = new JwtSecurityTokenHandler();
            principal = handler.ValidateToken(externalJwt, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = key,
                ValidateIssuer = false,
                ValidateAudience = false,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30),
            }, out _);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "External JWT validation failed");
            throw new Exception("Lỗi hệ thống: Xác thực token không thành công.");
        }
        finally
        {
            IdentityModelEventSource.ShowPII = false;
        }

        var userName = principal.FindFirstValue("userName")
                       ?? principal.FindFirstValue("username");
        var email = principal.FindFirstValue(ClaimTypes.Email)
                    ?? principal.FindFirstValue(JwtRegisteredClaimNames.Email);
        var fullName = principal.FindFirstValue("fullName")
                       ?? principal.FindFirstValue("name");

        AppUser? user = null;
        if (!string.IsNullOrWhiteSpace(userName))
            user = await userRepo.GetByUsernameOnlyAsync(userName, ct);
        if (user is null && !string.IsNullOrWhiteSpace(email))
            user = await userRepo.GetByEmailAsync(email, ct);

        if (user is null)
        {
            if (string.IsNullOrWhiteSpace(userName) && string.IsNullOrWhiteSpace(email))
                return null;

            var newUsername = !string.IsNullOrWhiteSpace(userName)
                ? userName
                : email!.Split('@')[0];

            var baseUsername = newUsername;
            var suffix = 0;
            while (await userRepo.GetByUsernameOnlyAsync(newUsername, ct) is not null)
                newUsername = $"{baseUsername}{++suffix}";

            user = new AppUser
            {
                Username = newUsername,
                Email = string.IsNullOrWhiteSpace(email) ? null : email,
                FullName = fullName,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString()),
                Role = UserRole.User,
                IsActive = true,
            };
            user = await userRepo.CreateAsync(user, ct);
            logger.LogInformation("Auto-provisioned user {Username} via external auth", user.Username);
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(fullName) && user.FullName != fullName)
            {
                user.FullName = fullName;
                await userRepo.UpdateAsync(user, ct);
            }
        }

        if (!user.IsActive) throw new Exception("Tài khoản của bạn đã bị vô hiệu hóa. Vui lòng liên hệ quản trị viên.");

        var access = GenerateAccessToken(user);
        var refresh = await CreateRefreshTokenAsync(user.Id, ct);
        return new LoginResponse(access,externalJwt, refresh.Token, AccessTokenMinutes * 60);
    }

    public async Task<LoginResponse?> RefreshAsync(RefreshTokenRequest req, CancellationToken ct = default)
    {
        var existing = await tokenRepo.GetByTokenAsync(req.RefreshToken, ct);
        if (existing is null || existing.IsRevoked || existing.ExpiresAt < DateTime.UtcNow) return null;

        await tokenRepo.RevokeAsync(req.RefreshToken, ct);

        var user = await userRepo.GetByIdAsync(existing.UserId, ct);
        if (user is null || !user.IsActive) return null;

        var access = GenerateAccessToken(user);
        
        var newRefresh = await CreateRefreshTokenAsync(user.Id, ct);
        return new LoginResponse(access,string.Empty, newRefresh.Token, AccessTokenMinutes * 60);
    }

    public async Task LogoutAsync(string refreshToken, CancellationToken ct = default)
    {
        await tokenRepo.RevokeAsync(refreshToken, ct);
    }

    public async Task<UserDto> CreateUserAsync(CreateUserRequest req, Guid createdBy, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(req.Username))
            throw new InvalidOperationException("Username is required");

        var byUsername = await userRepo.GetByUsernameOnlyAsync(req.Username, ct);
        if (byUsername is not null) throw new InvalidOperationException("Username already exists");

        if (!string.IsNullOrWhiteSpace(req.Email))
        {
            var byEmail = await userRepo.GetByEmailAsync(req.Email, ct);
            if (byEmail is not null) throw new InvalidOperationException("Email already exists");
        }

        var user = new AppUser
        {
            Username = req.Username,
            Email = string.IsNullOrWhiteSpace(req.Email) ? null : req.Email,
            FullName = req.FullName,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
            Role = req.Role,
        };
        var created = await userRepo.CreateAsync(user, ct);
        return ToDto(created);
    }

    private string GenerateAccessToken(AppUser user)
    {
        var jwtKey = config["Jwt:Secret"] ?? throw new InvalidOperationException("Jwt:Secret not configured");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email ?? ""),
            new Claim("username", user.Username),
            new Claim("fullName", user.FullName ?? user.Username),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };
        var token = new JwtSecurityToken(
            issuer: config["Jwt:Issuer"],
            audience: config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(AccessTokenMinutes),
            signingCredentials: creds);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private async Task<RefreshToken> CreateRefreshTokenAsync(Guid userId, CancellationToken ct)
    {
        var token = new RefreshToken
        {
            UserId = userId,
            Token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)),
            ExpiresAt = DateTime.UtcNow.AddDays(RefreshTokenDays),
        };
        return await tokenRepo.CreateAsync(token, ct);
    }

    private static UserDto ToDto(AppUser u) =>
        new(u.Id, u.Username, u.Email, u.FullName, u.Role, u.IsActive, u.CreatedAt);

}

