using DmsEngine.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DmsEngine.Pages;

public class ViewModel : PageModel
{
    private readonly DocumentRepository _repo;

    public DocumentRecord? Document { get; private set; }

    /// <summary>True when the current user can edit/upload/re-run OCR.</summary>
    public bool CanEdit { get; private set; }

    public ViewModel(DocumentRepository repo)
    {
        _repo = repo;
    }

    public IActionResult OnGet(string id)
    {
        Document = _repo.GetById(id);
        if (Document is null)
            return NotFound();

        CanEdit = User.IsInRole("DocumentManager") || User.IsInRole("SystemAdmin");
        return Page();
    }
}
