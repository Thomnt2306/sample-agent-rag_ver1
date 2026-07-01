using DmsEngine.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DmsEngine.Controllers;

[ApiController]
[Route("api/document-types")]
public class DocumentTypesController : ControllerBase
{
    private readonly DocumentTypeRepository _repo;

    public DocumentTypesController(DocumentTypeRepository repo)
    {
        _repo = repo;
    }

    /// <summary>List all document types (admin only).</summary>
    [HttpGet]
    [Authorize(Roles = "SystemAdmin")]
    public IActionResult GetAll()
    {
        return Ok(_repo.GetAll());
    }

    /// <summary>List active document types (public — used by frontend dropdowns and MCP tools).</summary>
    [HttpGet("active")]
    [AllowAnonymous]
    public IActionResult GetActive()
    {
        return Ok(_repo.GetActive());
    }

    public class CreateDocumentTypeRequest
    {
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public string? Description { get; set; }
    }

    /// <summary>Create a new document type.</summary>
    [HttpPost]
    [Authorize(Roles = "SystemAdmin")]
    public IActionResult Create([FromBody] CreateDocumentTypeRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Code))
            return BadRequest(new { error = "code_required" });
        if (string.IsNullOrWhiteSpace(req.Name))
            return BadRequest(new { error = "name_required" });

        // Normalize code to lowercase, no spaces
        var code = req.Code.Trim().ToLowerInvariant().Replace(' ', '_');

        // Check uniqueness
        if (_repo.GetByCode(code) is not null)
            return Conflict(new { error = "code_exists", code });

        var now = DateTime.UtcNow.ToString("o");
        var record = _repo.Insert(new DocumentTypeRecord(
            Id: Guid.NewGuid().ToString(),
            Code: code,
            Name: req.Name.Trim(),
            Description: req.Description?.Trim(),
            IsActive: true,
            CreatedAt: now,
            UpdatedAt: now
        ));

        return CreatedAtAction(nameof(GetAll), new { id = record.Id }, record);
    }

    public class UpdateDocumentTypeRequest
    {
        public string Name { get; set; } = "";
        public string? Description { get; set; }
        public bool IsActive { get; set; } = true;
    }

    /// <summary>Update an existing document type.</summary>
    [HttpPut("{id}")]
    [Authorize(Roles = "SystemAdmin")]
    public IActionResult Update(string id, [FromBody] UpdateDocumentTypeRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Name))
            return BadRequest(new { error = "name_required" });

        var updated = _repo.Update(id, req.Name.Trim(), req.Description?.Trim(), req.IsActive);
        return updated is null ? NotFound(new { error = "not_found" }) : Ok(updated);
    }

    /// <summary>Soft-delete a document type. Returns 409 if still in use.</summary>
    [HttpDelete("{id}")]
    [Authorize(Roles = "SystemAdmin")]
    public IActionResult Delete(string id)
    {
        var existing = _repo.GetById(id);
        if (existing is null) return NotFound(new { error = "not_found" });

        // Task 1.6: check IsInUse before deleting
        if (_repo.IsInUse(existing.Code))
            return Conflict(new
            {
                error = "document_type_in_use",
                message = $"Document type '{existing.Code}' is referenced by existing documents and cannot be deleted.",
            });

        _repo.SoftDelete(id);
        return NoContent();
    }
}
