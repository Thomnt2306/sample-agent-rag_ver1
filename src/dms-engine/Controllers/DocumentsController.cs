using System.Text.Json;
using DmsEngine.Data;
using DmsEngine.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DmsEngine.Controllers;

[ApiController]
[Route("health")]
public class HealthController : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public IActionResult GetHealth() => Ok(new { status = "ok" });
}

[ApiController]
[Route("api/documents")]
[Authorize]
public class DocumentsController : ControllerBase
{
    private readonly DocumentRepository _repo;
    private readonly DocumentTypeRepository _docTypeRepo;
    private readonly StorageService _storage;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DocumentsController> _logger;

    public DocumentsController(
        DocumentRepository repo,
        DocumentTypeRepository docTypeRepo,
        StorageService storage,
        IServiceScopeFactory scopeFactory,
        ILogger<DocumentsController> logger)
    {
        _repo = repo;
        _docTypeRepo = docTypeRepo;
        _storage = storage;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    /// <summary>Search documents using keyword LIKE search + optional advanced filters.</summary>
    [HttpPost("search")]
    public IActionResult Search([FromBody] DocumentSearchRequest request)
    {
        var q = request.Q;
        var doc_type = request.DocType;
        var issuing_org = request.IssuingOrg;
        var signer = request.Signer;
        var retention_period = request.RetentionPeriod;
        var issued_from = request.IssuedFrom;
        var issued_to = request.IssuedTo;
        var status = request.Status;
        var limit = request.Limit;
        var offset = request.Offset;

        bool hasAnyCriteria = !string.IsNullOrWhiteSpace(q)
            || !string.IsNullOrWhiteSpace(doc_type)
            || !string.IsNullOrWhiteSpace(issuing_org)
            || !string.IsNullOrWhiteSpace(signer)
            || !string.IsNullOrWhiteSpace(retention_period)
            || !string.IsNullOrWhiteSpace(issued_from)
            || !string.IsNullOrWhiteSpace(issued_to)
            || !string.IsNullOrWhiteSpace(status);

        limit = Math.Clamp(limit, 0, 100);
        offset = Math.Max(offset, 0);

        try
        {
            var (results, total) = _repo.SearchDocuments(
                query: q,
                limit: limit,
                offset: offset,
                docType: doc_type,
                issuingOrg: issuing_org,
                retentionPeriod: retention_period,
                issuedFrom: issued_from,
                issuedTo: issued_to,
                status: status,
                signer: signer);

            var response = new Dictionary<string, object?>
            {
                ["results"] = results,
                ["total"] = total,
                ["limit"] = limit,
                ["offset"] = offset,
            };
            return Ok(response);
        }
        catch (InvalidSearchQueryException)
        {
            return BadRequest(new { error = "invalid_query" });
        }
    }

    /// <summary>List documents with optional filters.</summary>
    [HttpGet]
    public IActionResult List(
        [FromQuery] string? status,
        [FromQuery] string? doc_type,
        [FromQuery] int limit = 20,
        [FromQuery] int offset = 0)
    {
        var (items, total) = _repo.ListDocuments(status, doc_type, limit, offset);
        return Ok(new { items, total, limit, offset });
    }

    /// <summary>Get a single document by ID.</summary>
    [HttpGet("{id}")]
    public IActionResult GetById(string id)
    {
        var doc = _repo.GetById(id);
        return doc is null ? NotFound(new { error = "not_found" }) : Ok(doc);
    }

    public class UploadRequest
    {
        public IFormFile? File { get; set; }
        public string? DocType { get; set; }
    }

    /// <summary>Upload a document and trigger OCR processing.</summary>
    [HttpPost]
    public async Task<IActionResult> Upload([FromForm] UploadRequest req)
    {
        var file = req.File;
        var doc_type = req.DocType;
        if (file is null)
            return BadRequest(new { error = "file_required" });

        var mimeType = file.ContentType?.Split(';')[0].Trim() ?? "";
        if (!_storage.IsMimeTypeAllowed(mimeType))
            return BadRequest(new { error = "unsupported_file_type" });

        var id = Guid.NewGuid().ToString();
        var now = DateTime.UtcNow.ToString("o");

        var (filePath, _) = await _storage.SaveFileAsync(file, id);

        var doc = _repo.InsertDocument(new DocumentRecord(
            Id: id,
            Filename: file.FileName,
            FilePath: filePath,
            MimeType: mimeType,
            DocType: doc_type,
            Status: "pending",
            ExtractedText: null,
            Confidence: null,
            Entities: null,
            Metadata: null,
            SummarizedText: null,
            CreatedAt: now,
            UpdatedAt: now
        ));

        _ = Task.Run(async () =>
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var ocr = scope.ServiceProvider.GetRequiredService<OcrService>();
            await ocr.ProcessAsync(id);
        });

        return CreatedAtAction(nameof(GetById), new { id }, doc);
    }

    /// <summary>Register a document with metadata only (no file required). doc_number is mandatory.</summary>
    [HttpPost("register")]
    [Authorize(Roles = "DocumentManager,SystemAdmin")]
    public IActionResult Register([FromBody] RegisterDocumentRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.DocNumber))
            return BadRequest(new { error = "doc_number_required", message = "Số ký hiệu (doc_number) là trường bắt buộc." });

        // Validate doc_type if provided
        if (!string.IsNullOrWhiteSpace(req.DocType))
        {
            var dt = _docTypeRepo.GetByCode(req.DocType);
            if (dt is null || !dt.IsActive)
                return BadRequest(new { error = "invalid_doc_type_code", message = $"Loại tài liệu '{req.DocType}' không tồn tại hoặc đã bị vô hiệu." });
        }

        // Validate retention_period if provided
        if (!string.IsNullOrWhiteSpace(req.RetentionPeriod)
            && !DocumentRepository.ValidRetentionPeriods.Contains(req.RetentionPeriod))
        {
            return BadRequest(new { error = "invalid_retention_period", valid_values = DocumentRepository.ValidRetentionPeriods });
        }

        // Validate document_code uniqueness if provided
        if (!string.IsNullOrWhiteSpace(req.DocumentCode)
            && _repo.IsDocumentCodeExists(req.DocumentCode))
        {
            return Conflict(new { error = "document_code_exists", document_code = req.DocumentCode });
        }

        var id = Guid.NewGuid().ToString();
        var now = DateTime.UtcNow.ToString("o");

        var doc = _repo.InsertDocument(new DocumentRecord(
            Id: id,
            Filename: req.DocNumber.Trim(),
            FilePath: null,
            MimeType: "application/octet-stream",
            DocType: req.DocType,
            Status: "pending",
            ExtractedText: null,
            Confidence: null,
            Entities: null,
            Metadata: null,
            SummarizedText: null,
            CreatedAt: now,
            UpdatedAt: now,
            DossierCode: req.DossierCode,
            DocumentCode: req.DocumentCode,
            DocNumber: req.DocNumber.Trim(),
            IssuedDate: req.IssuedDate,
            IssuingOrg: req.IssuingOrg,
            Subject: req.Subject,
            RetentionPeriod: req.RetentionPeriod
        ));

        return CreatedAtAction(nameof(GetById), new { id }, doc);
    }

    /// <summary>Upload a file to an existing document and trigger OCR.</summary>
    [HttpPost("{id}/file")]
    [Authorize(Roles = "DocumentManager,SystemAdmin")]
    public async Task<IActionResult> UploadFile(string id, IFormFile? file)
    {
        var doc = _repo.GetById(id);
        if (doc is null) return NotFound(new { error = "not_found" });

        if (file is null)
            return BadRequest(new { error = "file_required" });

        var mimeType = file.ContentType?.Split(';')[0].Trim() ?? "";
        if (!_storage.IsMimeTypeAllowed(mimeType))
            return BadRequest(new { error = "unsupported_file_type" });

        var (filePath, _) = await _storage.SaveFileAsync(file, id);

        var updated = _repo.UpdateDocument(id, new Dictionary<string, object?>
        {
            ["file_path"] = filePath,
            ["status"] = "processing",
        });

        _ = Task.Run(async () =>
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var ocr = scope.ServiceProvider.GetRequiredService<OcrService>();
            await ocr.ProcessAsync(id);
        });

        return Ok(updated);
    }

    /// <summary>Partially update a document's fields or trigger OCR.</summary>
    [HttpPatch("{id}")]
    public async Task<IActionResult> Patch(string id)
    {
        var doc = _repo.GetById(id);
        if (doc is null) return NotFound(new { error = "not_found" });

        using var sr = new StreamReader(Request.Body);
        var body = await sr.ReadToEndAsync();
        if (string.IsNullOrWhiteSpace(body))
            return BadRequest(new { error = "empty_body" });

        JsonDocument json;
        try
        {
            json = JsonDocument.Parse(body);
        }
        catch (JsonException)
        {
            return BadRequest(new { error = "invalid_json" });
        }

        var fields = new Dictionary<string, object?>();
        bool triggerOcr = false;

        foreach (var prop in json.RootElement.EnumerateObject())
        {
            switch (prop.Name)
            {
                case "trigger_ocr":
                    if (prop.Value.ValueKind == JsonValueKind.True) triggerOcr = true;
                    break;

                case "doc_type":
                {
                    var codeVal = prop.Value.ValueKind == JsonValueKind.Null ? null : prop.Value.GetString();
                    if (codeVal is not null)
                    {
                        var dt = _docTypeRepo.GetByCode(codeVal);
                        if (dt is null || !dt.IsActive)
                            return BadRequest(new { error = "invalid_doc_type_code", message = $"Loại tài liệu '{codeVal}' không tồn tại hoặc đã bị vô hiệu." });
                    }
                    fields["doc_type"] = codeVal;
                    break;
                }

                case "retention_period":
                {
                    var val = prop.Value.ValueKind == JsonValueKind.Null ? null : prop.Value.GetString();
                    if (val is not null && !DocumentRepository.ValidRetentionPeriods.Contains(val))
                        return BadRequest(new { error = "invalid_retention_period", valid_values = DocumentRepository.ValidRetentionPeriods });
                    fields["retention_period"] = val;
                    break;
                }

                case "issued_date":
                {
                    var val = prop.Value.ValueKind == JsonValueKind.Null ? null : prop.Value.GetString();
                    if (val is not null && !DateOnly.TryParseExact(val, "yyyy-MM-dd", out _))
                        return BadRequest(new { error = "invalid_date_format", message = "issued_date must be in YYYY-MM-DD format." });
                    fields["issued_date"] = val;
                    break;
                }

                case "document_code":
                {
                    var val = prop.Value.ValueKind == JsonValueKind.Null ? null : prop.Value.GetString();
                    if (val is not null && _repo.IsDocumentCodeExists(val, excludeId: id))
                        return Conflict(new { error = "document_code_exists", document_code = val });
                    fields["document_code"] = val;
                    break;
                }

                case "status":
                case "entities":
                case "metadata":
                case "extracted_text":
                case "summarized_text":
                case "dossier_code":
                case "doc_number":
                case "issuing_org":
                case "subject":
                case "signer":
                    fields[prop.Name] = prop.Value.ValueKind == JsonValueKind.Null
                        ? null
                        : prop.Value.GetString();
                    break;
            }
        }

        if (triggerOcr)
            fields["status"] = "processing";

        var updated = fields.Count > 0 ? _repo.UpdateDocument(id, fields) : doc;

        if (triggerOcr)
        {
            _ = Task.Run(async () =>
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var ocr = scope.ServiceProvider.GetRequiredService<OcrService>();
                await ocr.ProcessAsync(id);
            });
        }

        return Ok(updated);
    }

    /// <summary>Update the summarized_text field for a document.</summary>
    [HttpPatch("{id}/summary")]
    public async Task<IActionResult> PatchSummary(string id)
    {
        var doc = _repo.GetById(id);
        if (doc is null) return NotFound(new { error = "not_found" });

        using var sr = new StreamReader(Request.Body);
        var body = await sr.ReadToEndAsync();
        if (string.IsNullOrWhiteSpace(body))
            return BadRequest(new { error = "empty_body" });

        var json = JsonDocument.Parse(body);
        if (!json.RootElement.TryGetProperty("summarized_text", out var summaryProp))
            return BadRequest(new { error = "missing_field", message = "Request body must contain 'summarized_text'" });

        string? summaryValue = summaryProp.ValueKind == JsonValueKind.Null
            ? null
            : summaryProp.GetString();

        var updated = _repo.UpdateDocument(id, new Dictionary<string, object?>
        {
            ["summarized_text"] = summaryValue,
        });

        return Ok(updated);
    }

    /// <summary>Update the extracted_text field for a document.</summary>
    [HttpPatch("{id}/extracted-text")]
    public async Task<IActionResult> PatchExtractedText(string id)
    {
        var doc = _repo.GetById(id);
        if (doc is null) return NotFound(new { error = "not_found" });

        using var sr = new StreamReader(Request.Body);
        var body = await sr.ReadToEndAsync();
        if (string.IsNullOrWhiteSpace(body))
            return BadRequest(new { error = "empty_body" });

        JsonDocument json;
        try
        {
            json = JsonDocument.Parse(body);
        }
        catch (JsonException)
        {
            return BadRequest(new { error = "invalid_json" });
        }

        if (!json.RootElement.TryGetProperty("extracted_text", out var extractedTextProp))
            return BadRequest(new { error = "missing_field", message = "Request body must contain 'extracted_text'" });

        string? extractedTextValue = extractedTextProp.ValueKind == JsonValueKind.Null
            ? null
            : extractedTextProp.GetString();

        var updated = _repo.UpdateDocument(id, new Dictionary<string, object?>
        {
            ["extracted_text"] = extractedTextValue,
        });

        return Ok(updated);
    }

    /// <summary>Delete a document and its stored file.</summary>
    [HttpDelete("{id}")]
    public IActionResult Delete(string id)
    {
        var doc = _repo.GetById(id);
        if (doc is null) return NotFound(new { error = "not_found" });

        if (doc.FilePath is not null)
            _storage.DeleteFile(doc.FilePath);
        _repo.DeleteDocument(id);
        return NoContent();
    }

    /// <summary>Download the raw file for a document.</summary>
    [HttpGet("{id}/file")]
    public IActionResult DownloadFile(string id)
    {
        var doc = _repo.GetById(id);
        if (doc is null) return NotFound(new { error = "not_found" });

        if (doc.FilePath is null || !System.IO.File.Exists(doc.FilePath))
            return NotFound(new { error = "file_not_found" });

        var stream = System.IO.File.OpenRead(doc.FilePath);
        return File(stream, doc.MimeType, doc.Filename);
    }
}

/// <summary>Request body for POST /api/documents/register.</summary>
public class RegisterDocumentRequest
{
    /// <summary>Số ký hiệu văn bản (required).</summary>
    public string DocNumber { get; set; } = "";
    public string? DossierCode { get; set; }
    public string? DocumentCode { get; set; }
    public string? DocType { get; set; }
    public string? IssuedDate { get; set; }
    public string? IssuingOrg { get; set; }
    public string? Subject { get; set; }
    /// <summary>Thời hạn lưu trữ: 10y, 20y, 50y, permanent.</summary>
    public string? RetentionPeriod { get; set; }
}

public class DocumentSearchRequest
{
    public string? Q { get; set; }

    public string? DocType { get; set; }

    public string? IssuingOrg { get; set; }

    public string? Signer { get; set; }

    public string? RetentionPeriod { get; set; }

    public string? IssuedFrom { get; set; }

    public string? IssuedTo { get; set; }

    public string? Status { get; set; }

    public int Limit { get; set; } = 20;

    public int Offset { get; set; } = 0;
}