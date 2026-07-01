using DmsEngine.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DmsEngine.Pages.Documents;

[Authorize(Roles = "DocumentManager,SystemAdmin")]
public class RegisterModel : PageModel
{
    private readonly DocumentRepository _repo;
    private readonly DocumentTypeRepository _docTypeRepo;

    public RegisterInput Input { get; set; } = new();
    public string? SuccessId { get; private set; }
    public string? ErrorMessage { get; private set; }

    public RegisterModel(DocumentRepository repo, DocumentTypeRepository docTypeRepo)
    {
        _repo = repo;
        _docTypeRepo = docTypeRepo;
    }

    public void OnGet() { }

    public IActionResult OnPost(
        [FromForm] string? DocNumber,
        [FromForm] string? Subject,
        [FromForm] string? DocType,
        [FromForm] string? IssuingOrg,
        [FromForm] string? Signer,
        [FromForm] string? IssuedDate,
        [FromForm] string? RetentionPeriod,
        [FromForm] string? DossierCode,
        [FromForm] string? DocumentCode)
    {
        Input = new RegisterInput
        {
            DocNumber = DocNumber,
            Subject = Subject,
            DocType = DocType,
            IssuingOrg = IssuingOrg,
            Signer = Signer,
            IssuedDate = IssuedDate,
            RetentionPeriod = RetentionPeriod,
            DossierCode = DossierCode,
            DocumentCode = DocumentCode,
        };

        if (string.IsNullOrWhiteSpace(DocNumber))
        {
            ErrorMessage = "Số ký hiệu văn bản là trường bắt buộc.";
            return Page();
        }

        // Validate doc_type
        if (!string.IsNullOrWhiteSpace(DocType))
        {
            var dt = _docTypeRepo.GetByCode(DocType);
            if (dt is null || !dt.IsActive)
            {
                ErrorMessage = $"Loại tài liệu '{DocType}' không hợp lệ.";
                return Page();
            }
        }

        // Validate retention_period
        if (!string.IsNullOrWhiteSpace(RetentionPeriod)
            && !DocumentRepository.ValidRetentionPeriods.Contains(RetentionPeriod))
        {
            ErrorMessage = "Thời hạn lưu trữ không hợp lệ.";
            return Page();
        }

        // Validate document_code uniqueness
        if (!string.IsNullOrWhiteSpace(DocumentCode) && _repo.IsDocumentCodeExists(DocumentCode))
        {
            ErrorMessage = $"Mã tài liệu '{DocumentCode}' đã tồn tại.";
            return Page();
        }

        var id = Guid.NewGuid().ToString();
        var now = DateTime.UtcNow.ToString("o");

        _repo.InsertDocument(new DocumentRecord(
            Id: id,
            Filename: DocNumber!.Trim(),
            FilePath: null,
            MimeType: "application/octet-stream",
            DocType: string.IsNullOrWhiteSpace(DocType) ? null : DocType,
            Status: "pending",
            ExtractedText: null,
            Confidence: null,
            Entities: null,
            Metadata: null,
            SummarizedText: null,
            CreatedAt: now,
            UpdatedAt: now,
            DossierCode: DossierCode?.Trim(),
            DocumentCode: DocumentCode?.Trim(),
            DocNumber: DocNumber!.Trim(),
            IssuedDate: string.IsNullOrWhiteSpace(IssuedDate) ? null : IssuedDate,
            IssuingOrg: IssuingOrg?.Trim(),
            Subject: Subject?.Trim(),
            RetentionPeriod: string.IsNullOrWhiteSpace(RetentionPeriod) ? null : RetentionPeriod,
            Signer: Signer?.Trim()
        ));

        SuccessId = id;
        Input = new RegisterInput();
        return Page();
    }
}

public class RegisterInput
{
    public string? DocNumber { get; set; }
    public string? Subject { get; set; }
    public string? DocType { get; set; }
    public string? IssuingOrg { get; set; }
    public string? Signer { get; set; }
    public string? IssuedDate { get; set; }
    public string? RetentionPeriod { get; set; }
    public string? DossierCode { get; set; }
    public string? DocumentCode { get; set; }
}
