using System.Security.Claims;
using System.Text;
using AXChatbot.Application.DTOs;
using AXChatbot.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AXChatbot.Web.Extensions;
namespace AXChatbot.Web.Controllers.Api;

/// <summary>SSE streaming endpoint for agent chat within a session.</summary>
[ApiController]
[Route("api/sessions/{sessionId:guid}/chat")]
[Authorize]
public class ChatApiController(ChatService chatService) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost]
    public async Task Stream(
        Guid sessionId,
        [FromBody] SendMessageRequest req,
        CancellationToken ct)
    {
        Response.Headers["Content-Type"] = "text/event-stream";
        Response.Headers["Cache-Control"] = "no-cache";
        Response.Headers["X-Accel-Buffering"] = "no";
        Response.Headers["Connection"] = "keep-alive";

        var bearerToken = HttpContextExtensions.GetExternalServiceToken(HttpContext);

        try
        {
            await foreach (var chunk in chatService.StreamAsync(sessionId, UserId, req, bearerToken, ct))
            {
                var line = $"data: {chunk}\n\n";
                await Response.Body.WriteAsync(Encoding.UTF8.GetBytes(line), ct);
                await Response.Body.FlushAsync(ct);
            }
        }
        catch (KeyNotFoundException)
        {
            Response.StatusCode = 404;
        }
        catch (OperationCanceledException)
        {
            // Client disconnected — normal
        }
    }
}
