using DmsEngine.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DmsEngine.Pages.DocumentTypes;

[Authorize(Roles = "SystemAdmin")]
public class CreateDocumentTypeModel : PageModel
{
    private readonly DocumentTypeRepository _repo;

    [BindProperty] public string Code { get; set; } = "";
    [BindProperty] public string Name { get; set; } = "";
    [BindProperty] public string? Description { get; set; }

    public string? ErrorMessage { get; private set; }

    public CreateDocumentTypeModel(DocumentTypeRepository repo)
    {
        _repo = repo;
    }

    public void OnGet() { }

    public IActionResult OnPost()
    {
        if (string.IsNullOrWhiteSpace(Code))
        {
            ErrorMessage = "Mã loại tài liệu không được để trống.";
            return Page();
        }
        if (string.IsNullOrWhiteSpace(Name))
        {
            ErrorMessage = "Tên loại tài liệu không được để trống.";
            return Page();
        }

        var code = Code.Trim().ToLowerInvariant().Replace(' ', '_');
        if (_repo.GetByCode(code) is not null)
        {
            ErrorMessage = $"Mã loại '{code}' đã tồn tại. Vui lòng chọn mã khác.";
            return Page();
        }

        var now = DateTime.UtcNow.ToString("o");
        _repo.Insert(new DocumentTypeRecord(
            Id: Guid.NewGuid().ToString(),
            Code: code,
            Name: Name.Trim(),
            Description: Description?.Trim(),
            IsActive: true,
            CreatedAt: now,
            UpdatedAt: now
        ));

        return RedirectToPage("/DocumentTypes/Index", new { message = $"Đã thêm loại tài liệu '{Name}'." });
    }
}
