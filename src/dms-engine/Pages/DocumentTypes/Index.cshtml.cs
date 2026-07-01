using DmsEngine.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DmsEngine.Pages.DocumentTypes;

[Authorize(Roles = "SystemAdmin")]
public class DocumentTypesIndexModel : PageModel
{
    private readonly DocumentTypeRepository _repo;

    public List<DocumentTypeRecord> DocumentTypes { get; private set; } = new();
    public string? Message { get; private set; }

    public DocumentTypesIndexModel(DocumentTypeRepository repo)
    {
        _repo = repo;
    }

    public void OnGet([FromQuery] string? message)
    {
        DocumentTypes = _repo.GetAll();
        Message = message;
    }

    public IActionResult OnPostDelete(string id)
    {
        var existing = _repo.GetById(id);
        if (existing is null) return NotFound();

        if (_repo.IsInUse(existing.Code))
        {
            DocumentTypes = _repo.GetAll();
            Message = $"Không thể xóa loại '{existing.Name}' vì đang được sử dụng bởi các tài liệu.";
            return Page();
        }

        _repo.SoftDelete(id);
        return RedirectToPage(new { message = $"Đã xóa loại tài liệu '{existing.Name}'." });
    }
}
