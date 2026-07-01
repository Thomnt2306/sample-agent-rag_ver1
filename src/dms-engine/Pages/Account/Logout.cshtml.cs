using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DmsEngine.Pages.Account;

[Authorize]
public class LogoutModel : PageModel
{
    private readonly AppConfig _config;

    public LogoutModel(AppConfig config) => _config = config;

    /// <summary>
    /// GET-based federated logout for SSO flows (e.g. chatbot redirects here to destroy
    /// the dms-engine session, then follows redirect_uri back to the external app).
    /// The redirect_uri is validated against AllowedRedirectOrigins to prevent open redirect.
    /// Marked AllowAnonymous so it works even when the session has already expired.
    /// </summary>
    [AllowAnonymous]
    public async Task<IActionResult> OnGetAsync([FromQuery(Name = "redirect_uri")] string? redirectUri = null)
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

        if (!string.IsNullOrWhiteSpace(redirectUri) && IsAllowedRedirectUri(redirectUri))
            return Redirect(redirectUri);

        return RedirectToPage("/Account/Login");
    }

    /// <summary>Standard POST logout for the dms-engine web UI (CSRF-safe).</summary>
    public async Task<IActionResult> OnPostAsync()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToPage("/Account/Login");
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
