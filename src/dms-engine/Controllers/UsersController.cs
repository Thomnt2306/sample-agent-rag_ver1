using DmsEngine.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace DmsEngine.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = "SystemAdmin")]
public class UsersController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;

    public UsersController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    // GET /api/users?limit=20&offset=0
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int limit = 20, [FromQuery] int offset = 0)
    {
        limit = Math.Clamp(limit, 1, 100);
        offset = Math.Max(offset, 0);

        var total = _userManager.Users.Count();
        var users = _userManager.Users
            .OrderBy(u => u.UserName)
            .Skip(offset)
            .Take(limit)
            .ToList();

        var result = new List<object>();
        foreach (var u in users)
        {
            var roles = await _userManager.GetRolesAsync(u);
            result.Add(new { id = u.Id, email = u.Email, name = u.DisplayName, username = u.UserName, isActive = u.IsActive, roles });
        }

        return Ok(new { items = result, total, limit, offset });
    }

    // POST /api/users
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrWhiteSpace(req.Password))
            return BadRequest(new { error = "email_and_password_required" });

        var user = new ApplicationUser
        {
            UserName = req.Email,
            Email = req.Email,
            DisplayName = req.DisplayName ?? req.Email,
            EmailConfirmed = true,
            IsActive = true,
        };

        var result = await _userManager.CreateAsync(user, req.Password);
        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(e => e.Description);
            return BadRequest(new { error = "create_failed", details = errors });
        }

        if (req.Roles is { Length: > 0 })
        {
            string[] validRoles = ["SystemAdmin", "DocumentManager", "Viewer"];
            var rolesToAssign = req.Roles.Where(r => validRoles.Contains(r)).ToArray();
            if (rolesToAssign.Length > 0)
                await _userManager.AddToRolesAsync(user, rolesToAssign);
        }

        var assignedRoles = await _userManager.GetRolesAsync(user);
        return CreatedAtAction(nameof(List), null, new
        {
            id = user.Id,
            email = user.Email,
            name = user.DisplayName,
            username = user.UserName,
            roles = assignedRoles,
        });
    }

    // PUT /api/users/{id}/roles
    [HttpPut("{id}/roles")]
    public async Task<IActionResult> UpdateRoles(string id, [FromBody] UpdateRolesRequest req)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound(new { error = "user_not_found" });

        string[] validRoles = ["SystemAdmin", "DocumentManager", "Viewer"];
        var newRoles = (req.Roles ?? []).Where(r => validRoles.Contains(r)).ToArray();

        var currentRoles = await _userManager.GetRolesAsync(user);
        await _userManager.RemoveFromRolesAsync(user, currentRoles);
        if (newRoles.Length > 0)
            await _userManager.AddToRolesAsync(user, newRoles);

        var updatedRoles = await _userManager.GetRolesAsync(user);
        return Ok(new { id = user.Id, email = user.Email, name = user.DisplayName, roles = updatedRoles });
    }

    // DELETE /api/users/{id}
    [HttpDelete("{id}")]
    public async Task<IActionResult> Deactivate(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound(new { error = "user_not_found" });

        // Prevent deactivating the only admin
        var admins = await _userManager.GetUsersInRoleAsync("SystemAdmin");
        var isLastAdmin = admins.Count == 1 && admins[0].Id == user.Id;
        if (isLastAdmin)
            return BadRequest(new { error = "cannot_deactivate_last_admin" });

        user.IsActive = false;
        user.LockoutEnabled = true;
        user.LockoutEnd = DateTimeOffset.MaxValue;
        await _userManager.UpdateAsync(user);

        return NoContent();
    }
}

public record CreateUserRequest(string Email, string? DisplayName, string Password, string[]? Roles);
public record UpdateRolesRequest(string[]? Roles);
