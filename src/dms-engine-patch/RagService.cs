// src/dms-engine/Services/RagService.cs
// Gọi RAG Service để index tài liệu sau khi OCR hoàn thành.
// Đặt file này vào: src/dms-engine/Services/RagService.cs

using System.Text;
using System.Text.Json;

namespace DmsEngine.Services;

/// <summary>
/// Payload gửi lên RAG Service để index một tài liệu.
/// </summary>
public record RagIngestRequest(
    string DocId,
    string Text,
    Dictionary<string, string> Metadata
);

/// <summary>
/// Service gọi RAG Service để thực hiện ingestion (chunk + embed + store).
/// Được inject vào OcrService và gọi sau khi OCR thành công.
/// </summary>
public class RagService
{
    private readonly HttpClient _http;
    private readonly ILogger<RagService> _logger;
    private readonly string _ragServiceUrl;

    public RagService(HttpClient http, ILogger<RagService> logger, IConfiguration config)
    {
        _http = http;
        _logger = logger;
        _ragServiceUrl = config["RAG_SERVICE_URL"] ?? "http://rag-service:8100";
    }

    /// <summary>
    /// Gửi text và metadata lên RAG Service để index.
    /// Không throw exception — lỗi chỉ được log để tránh ảnh hưởng luồng OCR chính.
    /// </summary>
    public async Task IngestAsync(string docId, string text, string fileName, string docType)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            _logger.LogWarning("RagIngest skipped — empty text for doc {DocId}", docId);
            return;
        }

        var payload = new RagIngestRequest(
            DocId: docId,
            Text: text,
            Metadata: new Dictionary<string, string>
            {
                ["file_name"] = fileName ?? "",
                ["doc_type"]  = docType ?? "",
            }
        );

        var json    = JsonSerializer.Serialize(payload, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower });
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        try
        {
            var url      = $"{_ragServiceUrl}/ingest";
            var response = await _http.PostAsync(url, content);
            if (response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync();
                _logger.LogInformation("RagIngest OK — doc {DocId}: {Body}", docId, body);
            }
            else
            {
                _logger.LogWarning(
                    "RagIngest failed — doc {DocId}, status {Status}",
                    docId, (int)response.StatusCode
                );
            }
        }
        catch (Exception ex)
        {
            // Không re-throw — RAG là enhancement, không được block luồng chính
            _logger.LogError(ex, "RagIngest exception — doc {DocId}", docId);
        }
    }

    /// <summary>
    /// Xoá chunks của tài liệu trong RAG khi tài liệu bị xoá khỏi DMS.
    /// </summary>
    public async Task DeleteAsync(string docId)
    {
        try
        {
            var url      = $"{_ragServiceUrl}/documents/{docId}";
            var response = await _http.DeleteAsync(url);
            _logger.LogInformation(
                "RagDelete — doc {DocId}, status {Status}",
                docId, (int)response.StatusCode
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "RagDelete exception — doc {DocId}", docId);
        }
    }
}
