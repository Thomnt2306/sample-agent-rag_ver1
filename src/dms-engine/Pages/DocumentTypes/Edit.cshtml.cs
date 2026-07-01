using DmsEngine.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DmsEngine.Pages.DocumentTypes;

[Authorize(Roles = "SystemAdmin")]
public class EditDocumentTypeModel : PageModel
{
    private readonly DocumentTypeRepository _repo;

    [BindProperty] public string Id { get; set; } = "";
    [BindProperty] public string Code { get; set; } = "";
    [BindProperty] public string Name { get; set; } = "";
    [BindProperty] public string? Description { get; set; }
    [BindProperty] public bool IsActive { get; set; } = true;

    public string? ErrorMessage { get; private set; }

    public EditDocumentTypeModel(DocumentTypeRepository repo)
    {
        _repo = repo;
    }

    public IActionResult OnGet(string id)
    {
        var dt = _repo.GetById(id);
        if (dt is null) return NotFound();

        Id = dt.Id;
        Code = dt.Code;
        Name = dt.Name;
        Description = dt.Description;
        IsActive = dt.IsActive;
        return Page();
    }

    public IActionResult OnPost()
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            ErrorMessage = "Tên loại tài liệu không được để trống.";
            // Re-load Code for display
            var existing = _repo.GetById(Id);
            if (existing is not null) Code = existing.Code;
            return Page();
        }

        var updated = _repo.Update(Id, Name.Trim(), Description?.Trim(), IsActive);
        if (updated is null) return NotFound();

        return RedirectToPage("/DocumentTypes/Index", new { message = $"Đã cập nhật loại tài liệu '{updated.Name}'." });
    }
}
