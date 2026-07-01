using DmsEngine.Data;
using DmsEngine.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DmsEngine.Pages;

public class IndexModel : PageModel
{
    private readonly DocumentRepository _repo;
    private readonly StorageService _storage;
    private readonly OcrService _ocr;

    public List<DocumentRecord> Documents { get; private set; } = new();
    public int Total { get; private set; }
    public string? UploadError { get; private set; }

    public IndexModel(DocumentRepository repo, StorageService storage, OcrService ocr)
    {
        _repo = repo;
        _storage = storage;
        _ocr = ocr;
    }

    public void OnGet()
    {
        var (items, total) = _repo.ListDocuments(null, null, 100, 0);
        Documents = items;
        Total = total;
    }

    public async Task<IActionResult> OnPostAsync(IFormFile? file, string? docType)
    {
        if (file is null)
        {
            UploadError = "Please select a file.";
            OnGet();
            return Page();
        }

        var mimeType = file.ContentType?.Split(';')[0].Trim() ?? "";
        if (!_storage.IsMimeTypeAllowed(mimeType))
        {
            UploadError = $"Unsupported file type: {mimeType}. Allowed: PDF, JPEG, PNG.";
            OnGet();
            return Page();
        }

        var id = Guid.NewGuid().ToString();
        var now = DateTime.UtcNow.ToString("o");
        var (filePath, _) = await _storage.SaveFileAsync(file, id);

        _repo.InsertDocument(new DocumentRecord(
            Id: id,
            Filename: file.FileName,
            FilePath: filePath,
            MimeType: mimeType,
            DocType: docType,
            Status: "pending",
            ExtractedText: null,
            Confidence: null,
            Entities: null,
            Metadata: null,
            SummarizedText: null,
            CreatedAt: now,
            UpdatedAt: now
        ));

        _ = Task.Run(() => _ocr.ProcessAsync(id));

        return RedirectToPage();
    }

    public IActionResult OnPostDelete(string id)
    {
        var doc = _repo.GetById(id);
        if (doc is not null)
        {
            if (!string.IsNullOrEmpty(doc.FilePath))
                _storage.DeleteFile(doc.FilePath);
            _repo.DeleteDocument(id);
        }
        return RedirectToPage();
    }
}
