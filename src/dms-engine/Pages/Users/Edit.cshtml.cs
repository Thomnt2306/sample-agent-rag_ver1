using DmsEngine.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DmsEngine.Pages.Users;

[Authorize(Roles = "SystemAdmin")]
public class EditUserModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public EditUserModel(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    [BindProperty]
    public string UserId { get; set; } = "";

    [BindProperty]
    public EditInput Input { get; set; } = new();

    public List<string> AvailableRoles { get; private set; } = new();
    public string? ErrorMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync(string id)
    {
        LoadRoles();
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();

        UserId = user.Id;
        var roles = await _userManager.GetRolesAsync(user);
        Input = new EditInput
        {
            DisplayName = user.DisplayName,
            Email = user.Email ?? "",
            SelectedRoles = roles.ToList(),
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        LoadRoles();

        var user = await _userManager.FindByIdAsync(UserId);
        if (user is null) return NotFound();

        // Update fields
        user.DisplayName = (Input.DisplayName ?? user.UserName ?? "").Trim();
        user.Email = Input.Email.Trim();
        user.NormalizedEmail = Input.Email.Trim().ToUpperInvariant();

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            ErrorMessage = string.Join(" ", updateResult.Errors.Select(e => e.Description));
            return Page();
        }

        // Sync roles
        var currentRoles = await _userManager.GetRolesAsync(user);
        var toRemove = currentRoles.Except(Input.SelectedRoles).ToList();
        var toAdd = Input.SelectedRoles.Intersect(AvailableRoles).Except(currentRoles).ToList();
        if (toRemove.Count > 0) await _userManager.RemoveFromRolesAsync(user, toRemove);
        if (toAdd.Count > 0) await _userManager.AddToRolesAsync(user, toAdd);

        // Optional: reset password
        if (!string.IsNullOrWhiteSpace(Input.NewPassword))
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var pwResult = await _userManager.ResetPasswordAsync(user, token, Input.NewPassword);
            if (!pwResult.Succeeded)
            {
                ErrorMessage = string.Join(" ", pwResult.Errors.Select(e => e.Description));
                return Page();
            }
        }

        return RedirectToPage("/Users/Index", new { success = "updated" });
    }

    private void LoadRoles()
    {
        AvailableRoles = _roleManager.Roles.Select(r => r.Name!).OrderBy(n => n).ToList();
    }

    public class EditInput
    {
        public string DisplayName { get; set; } = "";
        public string Email { get; set; } = "";
        public List<string> SelectedRoles { get; set; } = new();
        public string? NewPassword { get; set; }
    }
}
