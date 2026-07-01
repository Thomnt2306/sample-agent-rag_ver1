using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AXChatbot.Web.Controllers.Pages;

/// <summary>Page controller for the main chat UI (requires authentication).</summary>
[Authorize]
[Controller]
[Route("")]
public class ChatPageController : Controller
{
    [HttpGet("")]
    [HttpGet("chat")]
    public IActionResult Index()
    {
        var username = User.FindFirstValue("username")
                       ?? User.FindFirstValue("fullName")
                       ?? User.FindFirstValue(ClaimTypes.Email)
                       ?? "Người dùng";
        ViewBag.CurrentUsername = username;
        ViewBag.IsAdmin = User.IsInRole("Admin");
        return View("~/Views/Chat/Index.cshtml");
    }
}

