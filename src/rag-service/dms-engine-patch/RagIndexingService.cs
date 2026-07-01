// src/dms-engine/Services/RagIndexingService.cs
// Tự động gọi rag-service để index / xoá document sau khi OCR hoàn tất.

using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace DmsEngine.Services;

// ---------------------------------------------------------------------------
// Options
// ---------------------------------------------------------------------------

public class RagServiceOptions
{
    public const string SectionName = "RagService";

    /// <summary>URL của rag-service, ví dụ http://rag-service:8000</summary>
    public string BaseUrl { get; set; } = "";

    /// <summary>Nếu rỗng → bỏ qua; nếu có → gửi header X-Webhook-Signature</summary>
    public string WebhookSecret { get; set; } = "";

    /// <summary>Tự động index khi OCR hoàn tất</summary>
    public bool Enabled { get; set; } = true;
}

// ---------------------------------------------------------------------------
// DTOs (khớp với models.py trong rag-service)
// ---------------------------------------------------------------------------

file record IndexPayload(
    [property: JsonPropertyName("doc_id")]        string DocId,
    [property: JsonPropertyName("extracted_text")] string ExtractedText,
    [property: JsonPropertyName("doc_type")]       string? DocType,
    [property: JsonPropertyName("file_name")]      string? FileName,
    [property: JsonPropertyName("entities")]       Dictionary<string, object>? Entities
);

// ---------------------------------------------------------------------------
// Service
// ---------------------------------------------------------------------------

public interface IRagIndexingService
{
    /// <summary>Gửi yêu cầu index document (gọi sau khi OCR hoàn tất).</summary>
    Task IndexAsync(
        string docId,
        string extractedText,
        string? docType = null,
        string? fileName = null,
        Dictionary<string, object>? entities = null,
        CancellationToken ct = default);

    /// <summary>Gửi yêu cầu xoá document khỏi vector DB.</summary>
    Task DeleteAsync(string docId, CancellationToken ct = default);
}

public class RagIndexingService : IRagIndexingService
{
    private readonly HttpClient _http;
    private readonly RagServiceOptions _opts;
    private readonly ILogger<RagIndexingService> _logger;

    private static readonly JsonSerializerOptions _json = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public RagIndexingService(
        HttpClient http,
        IOptions<RagServiceOptions> opts,
        ILogger<RagIndexingService> logger)
    {
        _http   = http;
        _opts   = opts.Value;
        _logger = logger;
    }

    public async Task IndexAsync(
        string docId,
        string extractedText,
        string? docType  = null,
        string? fileName = null,
        Dictionary<string, object>? entities = null,
        CancellationToken ct = default)
    {
        if (!_opts.Enabled || string.IsNullOrEmpty(_opts.BaseUrl))
        {
            _logger.LogDebug("RagIndexingService disabled — bỏ qua index cho doc {DocId}", docId);
            return;
        }

        var payload = new IndexPayload(docId, extractedText, docType, fileName, entities);
        var body    = JsonSerializer.Serialize(payload, _json);
        var content = new StringContent(body, Encoding.UTF8, "application/json");

        if (!string.IsNullOrEmpty(_opts.WebhookSecret))
            content.Headers.Add("X-Webhook-Signature", $"sha256={ComputeHmac(body)}");

        try
        {
            var url      = $"{_opts.BaseUrl.TrimEnd('/')}/index";
            var response = await _http.PostAsync(url, content, ct);
            response.EnsureSuccessStatusCode();
            _logger.LogInformation("RAG index queued: doc_id={DocId}", docId);
        }
        catch (Exception ex)
        {
            // Không throw — lỗi RAG không được làm hỏng luồng DMS chính
            _logger.LogWarning(ex, "RAG index thất bại cho doc_id={DocId} — tiếp tục", docId);
        }
    }

    public async Task DeleteAsync(string docId, CancellationToken ct = default)
    {
        if (!_opts.Enabled || string.IsNullOrEmpty(_opts.BaseUrl))
            return;

        try
        {
            var url      = $"{_opts.BaseUrl.TrimEnd('/')}/index/{Uri.EscapeDataString(docId)}";
            var response = await _http.DeleteAsync(url, ct);
            response.EnsureSuccessStatusCode();
            _logger.LogInformation("RAG delete done: doc_id={DocId}", docId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "RAG delete thất bại cho doc_id={DocId} — tiếp tục", docId);
        }
    }

    private string ComputeHmac(string data)
    {
        var keyBytes  = Encoding.UTF8.GetBytes(_opts.WebhookSecret);
        var dataBytes = Encoding.UTF8.GetBytes(data);
        using var hmac = new System.Security.Cryptography.HMACSHA256(keyBytes);
        var hash = hmac.ComputeHash(dataBytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
