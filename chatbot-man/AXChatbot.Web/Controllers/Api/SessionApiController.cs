using System.Security.Claims;
using AXChatbot.Application.DTOs;
using AXChatbot.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AXChatbot.Web.Controllers.Api;

/// <summary>REST API endpoints for session management (CRUD).</summary>
[ApiController]
[Route("api/sessions")]
[Authorize]
public class SessionApiController(SessionService sessionService) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var sessions = await sessionService.GetByUserAsync(UserId, ct);
        return Ok(sessions);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSessionRequest req, CancellationToken ct)
    {
        var session = await sessionService.CreateAsync(UserId, req, ct);
        return CreatedAtAction(nameof(GetById), new { id = session.Id }, session);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var session = await sessionService.GetByIdAsync(id, UserId, ct);
        if (session is null) return NotFound();
        return Ok(session);
    }

    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateSessionRequest req, CancellationToken ct)
    {
        var session = await sessionService.UpdateAsync(id, UserId, req, ct);
        if (session is null) return NotFound();
        return Ok(session);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var deleted = await sessionService.DeleteAsync(id, UserId, ct);
        if (!deleted) return NotFound();
        return NoContent();
    }
}
