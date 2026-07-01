namespace AXChatbot.Web.Extensions;

public static class HttpContextExtensions
{
    public const string InternalChatBotToken = "access_token";
    public const string ExternalServiceToken = "external_access_token";

    public static string? GetInternalChatBotToken(
        this HttpContext context)
    {
        return context.Request.Cookies.TryGetValue(
            InternalChatBotToken,
            out var token)
            ? token
            : null;
    }

    public static string? GetExternalServiceToken(
        this HttpContext context)
    {
        return context.Request.Cookies.TryGetValue(
            ExternalServiceToken,
            out var token)
            ? token
            : null;
    }
    public static void SetInternalChatBotToken(
        this HttpContext context,
        string token,
        int expiresInSeconds)
    {
        context.Response.Cookies.Append(InternalChatBotToken, token, new CookieOptions
        {
            HttpOnly = true,
            Secure = false, // set true in production behind HTTPS
            SameSite = SameSiteMode.Strict,
            MaxAge = TimeSpan.FromSeconds(expiresInSeconds),
        });
    }
    public static void SetExternalServiceToken(
        this HttpContext context,
        string token,
        int expiresInSeconds)
    {
        context.Response.Cookies.Append(ExternalServiceToken, token, new CookieOptions
        {
            HttpOnly = true,
            Secure = false, // set true in production behind HTTPS
            SameSite = SameSiteMode.Strict,
            MaxAge = TimeSpan.FromSeconds(expiresInSeconds),
        });
    }
}