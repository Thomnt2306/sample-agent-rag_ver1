using System.Net.Http.Json;
using System.Text.Json.Serialization;
using AXChatbot.Domain.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;

namespace AXChatbot.Infrastructure.ExternalServices;

/// <summary>
/// Calls the DMS Engine /api/auth/login endpoint to obtain a JWT for remote-auth mode.
/// </summary>
public class DmsAuthHttpClient: IDmsAuthClient
{
    private readonly string _loginEndpoint;
    private readonly HttpClient httpClient;
    private readonly ILogger<DmsAuthHttpClient> logger;
    private readonly IConfiguration configuration;

    public DmsAuthHttpClient(HttpClient httpClient, ILogger<DmsAuthHttpClient> logger, IConfiguration configuration)
    {
        this.httpClient = httpClient;
        this.logger = logger;
        this.configuration = configuration;
        _loginEndpoint = configuration["Auth:LoginEndpoint"];
        logger.LogDebug("DmsAuthHttpClient initialized with login endpoint: {LoginEndpoint}", _loginEndpoint);
        if(string.IsNullOrEmpty(_loginEndpoint))
        {
            _loginEndpoint = "/api/auth/login"; // default endpoint if not configured
        }
    }

    public async Task<string?> GetAccessTokenAsync(string username, string password, CancellationToken ct = default)
    {
        try
        {
            var resp = await httpClient.PostAsJsonAsync(
                _loginEndpoint,
                new { Username = username, Password = password },
                ct);

            if (!resp.IsSuccessStatusCode) return null;

            var body = await resp.Content.ReadFromJsonAsync<DmsLoginResponse>(ct);
            return body?.AccessToken;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "DMS Engine login call failed for user {Username}", username);
            return null;
        }
    }

    private sealed record DmsLoginResponse(
        [property: JsonPropertyName("access_token")] string? AccessToken);
}
