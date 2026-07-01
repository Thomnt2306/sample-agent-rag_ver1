using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AXChatbot.Web.Controllers.Pages;

/// <summary>Page controller for admin management views (admin role required).</summary>
[Authorize(Roles = "Admin")]
[Controller]
[Route("admin")]
public class AdminPageController : Controller
{
    [HttpGet("")]
    public IActionResult Index() => View("~/Views/Admin/Index.cshtml");

    [HttpGet("users")]
    public IActionResult Users() => View("~/Views/Admin/Users.cshtml");

    [HttpGet("llm-configs")]
    public IActionResult LLMConfigs() => View("~/Views/Admin/LLMConfigs.cshtml");
}
