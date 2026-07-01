using DmsEngine.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DmsEngine.Pages.Users;

[Authorize(Roles = "SystemAdmin")]
public class UsersIndexModel : PageModel
{
    private readonly UserManager<ApplicationUser> _userManager;

    public UsersIndexModel(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public List<UserRow> Users { get; private set; } = new();
    public string? SuccessMessage { get; private set; }
    public string? CurrentUserId { get; private set; }

    public async Task OnGetAsync(string? success)
    {
        CurrentUserId = _userManager.GetUserId(User);
        SuccessMessage = success switch
        {
            "created" => "Đã tạo người dùng thành công.",
            "updated" => "Đã cập nhật thông tin thành công.",
            "deleted" => "Đã xóa người dùng thành công.",
            _ => null,
        };
        await LoadUsersAsync();
    }

    public async Task<IActionResult> OnPostToggleActiveAsync(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();

        if (user.IsActive)
        {
            // Lock out
            user.IsActive = false;
            user.LockoutEnd = DateTimeOffset.MaxValue;
            user.LockoutEnabled = true;
        }
        else
        {
            // Unlock
            user.IsActive = true;
            user.LockoutEnd = null;
            user.LockoutEnabled = false;
        }

        await _userManager.UpdateAsync(user);
        return RedirectToPage(new { success = "updated" });
    }

    private async Task LoadUsersAsync()
    {
        var users = _userManager.Users.OrderBy(u => u.UserName).ToList();
        foreach (var u in users)
        {
            var roles = await _userManager.GetRolesAsync(u);
            Users.Add(new UserRow(
                Id: u.Id,
                UserName: u.UserName ?? "",
                Email: u.Email ?? "",
                DisplayName: u.DisplayName,
                IsActive: u.IsActive,
                Roles: roles.ToList()
            ));
        }
    }

    public record UserRow(
        string Id,
        string UserName,
        string Email,
        string DisplayName,
        bool IsActive,
        List<string> Roles
    );
}
