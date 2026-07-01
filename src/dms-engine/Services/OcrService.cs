using System.Text.Json;
using DmsEngine.Data;

namespace DmsEngine.Services;

public class OcrService
{
    private readonly IHttpClientFactory _httpFactory;
    private readonly DocumentRepository _repo;
    private readonly AppConfig _config;
    private readonly ILogger<OcrService> _logger;

    public OcrService(
        IHttpClientFactory httpFactory,
        DocumentRepository repo,
        AppConfig config,
        ILogger<OcrService> logger)
    {
        _httpFactory = httpFactory;
        _repo = repo;
        _config = config;
        _logger = logger;
    }

    public async Task ProcessAsync(string documentId)
    {
        var doc = _repo.GetById(documentId);
        if (doc is null)
        {
            _logger.LogWarning("OCR: document {Id} not found", documentId);
            return;
        }

        // Mark as processing
        _repo.UpdateDocument(documentId, new Dictionary<string, object?> { ["status"] = "processing" });
        _logger.LogInformation("OCR: started processing document {Id}", documentId);

        try
        {
            using var client = _httpFactory.CreateClient("ocr-engine");
            using var content = new MultipartFormDataContent();
            var fileBytes = await File.ReadAllBytesAsync(doc.FilePath);
            var fileContent = new ByteArrayContent(fileBytes);
            fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(doc.MimeType);
            content.Add(fileContent, "file", doc.Filename);

            var response = await client.PostAsync("/extract", content);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync();
                SetFailed(documentId, $"OCR engine returned {(int)response.StatusCode}: {errorBody}");
                return;
            }

            var responseBody = await response.Content.ReadAsStringAsync();
            var ocrResult = JsonSerializer.Deserialize<OcrResponse>(responseBody,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (ocrResult is null)
            {
                SetFailed(documentId, "OCR engine returned unparseable response");
                return;
            }

            // Always set needs_review after successful OCR so the AI agent can review.
            // PaddleOCR confidence does not reflect Vietnamese diacritic quality
            // (can report >0.9 while diacritics are completely missing), so it
            // cannot be used as an auto-approve criterion.
            const string status = "needs_review";

            _repo.UpdateDocument(documentId, new Dictionary<string, object?>
            {
                ["status"] = status,
                ["extracted_text"] = ocrResult.Text,
                ["confidence"] = ocrResult.Confidence,
                ["entities"] = ocrResult.Entities is not null
                    ? JsonSerializer.Serialize(ocrResult.Entities)
                    : null,
            });

            _logger.LogInformation(
                "OCR: document {Id} completed with status={Status} confidence={Confidence}",
                documentId, status, ocrResult.Confidence);
        }
        catch (HttpRequestException ex)
        {
            SetFailed(documentId, $"OCR engine unreachable: {ex.Message}");
        }
        catch (Exception ex)
        {
            SetFailed(documentId, $"Unexpected error: {ex.Message}");
        }
    }

    private void SetFailed(string documentId, string reason)
    {
        _logger.LogWarning("OCR: document {Id} failed — {Reason}", documentId, reason);
        var meta = JsonSerializer.Serialize(new { ocr_error = reason });
        _repo.UpdateDocument(documentId, new Dictionary<string, object?>
        {
            ["status"] = "failed",
            ["metadata"] = meta,
        });
    }

    private record OcrResponse(
        string? Text,
        double Confidence,
        JsonElement? Entities
    );
}
