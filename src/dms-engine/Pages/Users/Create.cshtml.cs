using DmsEngine.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DmsEngine.Pages.Users;

[Authorize(Roles = "SystemAdmin")]
public class CreateUserModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public CreateUserModel(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    [BindProperty]
    public CreateInput Input { get; set; } = new();

    public List<string> AvailableRoles { get; private set; } = new();
    public string? ErrorMessage { get; private set; }

    public void OnGet()
    {
        LoadRoles();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        LoadRoles();

        if (string.IsNullOrWhiteSpace(Input.Email) || string.IsNullOrWhiteSpace(Input.UserName)
            || string.IsNullOrWhiteSpace(Input.Password))
        {
            ErrorMessage = "Vui lòng điền đầy đủ các trường bắt buộc.";
            return Page();
        }

        var user = new ApplicationUser
        {
            UserName = Input.UserName.Trim(),
            Email = Input.Email.Trim(),
            DisplayName = (Input.DisplayName ?? Input.UserName).Trim(),
            IsActive = true,
            EmailConfirmed = true,
        };

        var result = await _userManager.CreateAsync(user, Input.Password);
        if (!result.Succeeded)
        {
            ErrorMessage = string.Join(" ", result.Errors.Select(e => e.Description));
            return Page();
        }

        if (Input.SelectedRoles.Count > 0)
            await _userManager.AddToRolesAsync(user, Input.SelectedRoles.Intersect(AvailableRoles));

        return RedirectToPage("/Users/Index", new { success = "created" });
    }

    private void LoadRoles()
    {
        AvailableRoles = _roleManager.Roles.Select(r => r.Name!).OrderBy(n => n).ToList();
    }

    public class CreateInput
    {
        public string? DisplayName { get; set; }
        public string Email { get; set; } = "";
        public string UserName { get; set; } = "";
        public string Password { get; set; } = "";
        public List<string> SelectedRoles { get; set; } = new();
    }
}
