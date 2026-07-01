using System.Security.Claims;
using DmsEngine.Data;
using DmsEngine.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;

namespace DmsEngine.Pages.Account;

public class LoginModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly JwtService _jwtService;
    private readonly AppConfig _config;
    private readonly ILogger<LoginModel> _logger;

    public LoginModel(
        UserManager<ApplicationUser> userManager,
        JwtService jwtService,
        AppConfig config,
        ILogger<LoginModel> logger)
    {
        _userManager = userManager;
        _jwtService = jwtService;
        _config = config;
        _logger = logger;
    }

    [BindProperty(SupportsGet = true)]
    public string? RedirectUri { get; set; }

    [BindProperty]
    public LoginInputModel Input { get; set; } = new();

    public string? ErrorMessage { get; set; }

    /// <summary>
    /// If the user already has an active session and a valid redirect_uri is provided,
    /// issue a JWT and redirect immediately (SSO auto-login for integrated apps like the chatbot).
    /// </summary>
    public async Task<IActionResult> OnGetAsync()
    {
        // [BindProperty(SupportsGet = true)] uses case-insensitive but NOT underscore-normalised
        // matching, so the OAuth-convention query param 'redirect_uri' (snake_case) does NOT
        // automatically bind to 'RedirectUri' (PascalCase, no separator).
        // Read it explicitly as a fallback.
        if (string.IsNullOrEmpty(RedirectUri))
        {
            var raw = Request.Query["redirect_uri"].ToString();
            if (!string.IsNullOrEmpty(raw))
                RedirectUri = raw;
        }

        if (User.Identity?.IsAuthenticated == true && !string.IsNullOrWhiteSpace(RedirectUri))
        {
            if (IsAllowedRedirectUri(RedirectUri))
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (userId is not null)
                {
                    var user = await _userManager.FindByIdAsync(userId);
                    if (user?.IsActive == true)
                    {
                        var roles = await _userManager.GetRolesAsync(user);
                        var jwt = _jwtService.GenerateAccessToken(user, roles);
                        _logger.LogInformation(
                            "SSO auto-redirect: user {UserName} ({UserId}) → {RedirectUri}",
                            user.UserName, userId, RedirectUri);
                        var sep = RedirectUri.Contains('?') ? '&' : '?';
                        return Redirect($"{RedirectUri}{sep}token={Uri.EscapeDataString(jwt)}");
                    }
                }
            }
            else
            {
                _logger.LogWarning(
                    "SSO auto-redirect blocked: origin not in AllowedRedirectOrigins. redirect_uri={RedirectUri}",
                    RedirectUri);
            }
        }
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrWhiteSpace(Input.EmailOrUsername) || string.IsNullOrWhiteSpace(Input.Password))
        {
            ErrorMessage = "Vui lòng nhập email và mật khẩu.";
            return Page();
        }

        // Validate credentials
        var user = await _userManager.FindByEmailAsync(Input.EmailOrUsername)
                   ?? await _userManager.FindByNameAsync(Input.EmailOrUsername);

        if (user is null || !user.IsActive || !await _userManager.CheckPasswordAsync(user, Input.Password))
        {
            _logger.LogWarning("Failed login attempt for identifier '{Identifier}'", Input.EmailOrUsername);
            ErrorMessage = "Email hoặc mật khẩu không đúng.";
            return Page();
        }

        var roles = await _userManager.GetRolesAsync(user);
        var jwt = _jwtService.GenerateAccessToken(user, roles);

        // Build cookie principal for browser sessions
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName!),
            new(ClaimTypes.Email, user.Email ?? ""),
            new("display_name", user.DisplayName),
        };
        foreach (var role in roles)
            claims.Add(new Claim(ClaimTypes.Role, role));

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

        // SSO redirect flow: if redirect_uri is provided and allowed, redirect with token
        if (!string.IsNullOrWhiteSpace(RedirectUri))
        {
            _logger.LogInformation(
                "SSO check: redirect_uri={RedirectUri}, AllowedOrigins=[{Origins}]",
                RedirectUri,
                string.Join(", ", _config.AllowedRedirectOrigins));

            if (IsAllowedRedirectUri(RedirectUri))
            {
                _logger.LogInformation(
                    "SSO login: user {UserName} authenticated, redirecting to {RedirectUri}",
                    user.UserName, RedirectUri);
                var separator = RedirectUri.Contains('?') ? '&' : '?';
                return Redirect($"{RedirectUri}{separator}token={Uri.EscapeDataString(jwt)}");
            }

            _logger.LogWarning(
                "SSO: redirect_uri={RedirectUri} not in AllowedRedirectOrigins — falling back to /Index",
                RedirectUri);
        }

        _logger.LogInformation("Login: user {UserName} authenticated, redirecting to /Index", user.UserName);
        return RedirectToPage("/Index");
    }

    private bool IsAllowedRedirectUri(string redirectUri)
    {
        if (_config.AllowedRedirectOrigins.Length == 0)
            return false;

        if (!Uri.TryCreate(redirectUri, UriKind.Absolute, out var uri))
            return false;

        var origin = $"{uri.Scheme}://{uri.Authority}";
        return _config.AllowedRedirectOrigins
            .Any(allowed => string.Equals(allowed.TrimEnd('/'), origin.TrimEnd('/'),
                StringComparison.OrdinalIgnoreCase));
    }
}

public class LoginInputModel
{
    public string EmailOrUsername { get; set; } = "";
    public string Password { get; set; } = "";
}
