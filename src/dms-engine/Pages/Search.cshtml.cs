using DmsEngine.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DmsEngine.Pages;

public class SearchModel : PageModel
{
    private readonly DocumentRepository _repo;

    [BindProperty(SupportsGet = true)]
    public string? Q { get; set; }

    [BindProperty(SupportsGet = true)]
    public int Limit { get; set; } = 20;

    [BindProperty(SupportsGet = true)]
    public int Offset { get; set; }

    // Filter parameters (Task 5.2)
    [BindProperty(SupportsGet = true)]
    public string? DocType { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? IssuingOrg { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? RetentionPeriod { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? IssuedFrom { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? IssuedTo { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Status { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Signer { get; set; }

    public List<SearchResult> Results { get; private set; } = new();

    public int Total { get; private set; }

    public bool WasSearched { get; private set; }

    public string? SearchError { get; private set; }

    public int CurrentPage => (Offset / Limit) + 1;

    public bool HasPrevious => Offset > 0;

    public bool HasNext => Offset + Limit < Total;

    public int PreviousOffset => Math.Max(Offset - Limit, 0);

    public int NextOffset => Offset + Limit;

    public bool HasFilters =>
        !string.IsNullOrWhiteSpace(DocType) ||
        !string.IsNullOrWhiteSpace(IssuingOrg) ||
        !string.IsNullOrWhiteSpace(Signer) ||
        !string.IsNullOrWhiteSpace(RetentionPeriod) ||
        !string.IsNullOrWhiteSpace(IssuedFrom) ||
        !string.IsNullOrWhiteSpace(IssuedTo) ||
        !string.IsNullOrWhiteSpace(Status);

    public SearchModel(DocumentRepository repo)
    {
        _repo = repo;
    }

    public void OnGet()
    {
        Limit = Math.Clamp(Limit, 1, 100);
        Offset = Math.Max(Offset, 0);

        // Treat any query parameters as an intent to search
        WasSearched = HttpContext.Request.Query.Count > 0;
        if (!WasSearched) return;

        try
        {
            var (items, total) = _repo.SearchDocuments(
                query: Q,
                limit: Limit,
                offset: Offset,
                docType: DocType,
                issuingOrg: IssuingOrg,
                retentionPeriod: RetentionPeriod,
                issuedFrom: IssuedFrom,
                issuedTo: IssuedTo,
                status: Status,
                signer: Signer);
            Results = items;
            Total = total;
        }
        catch (InvalidSearchQueryException)
        {
            SearchError = "Cú pháp tìm kiếm không hợp lệ.";
        }
    }
}
