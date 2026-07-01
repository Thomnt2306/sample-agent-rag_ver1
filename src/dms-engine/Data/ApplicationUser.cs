using Microsoft.AspNetCore.Identity;

namespace DmsEngine.Data;

/// <summary>Application user extending ASP.NET Core Identity.</summary>
public class ApplicationUser : IdentityUser
{
    public string DisplayName { get; set; } = "";
    public bool IsActive { get; set; } = true;
}
