using System.Security.Claims;
using DuanNet.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DuanNet.Controllers;

public class ChatMessageInput
{
    public string Role { get; set; } = "";
    public string Content { get; set; } = "";
}

public class ChatRequest
{
    public List<ChatMessageInput> Messages { get; set; } = [];
    public bool AllowActions { get; set; }
}

[Authorize(Roles = "Admin")]
public class AssistantController(AssistantService assistant) : Controller
{
    public IActionResult Index()
    {
        ViewBag.HasApiKey = assistant.HasApiKey;
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Chat([FromBody] ChatRequest request, CancellationToken ct)
    {
        var turns = (request.Messages ?? [])
            .Where(m => (m.Role is "user" or "assistant") && !string.IsNullOrWhiteSpace(m.Content))
            .TakeLast(20)
            .Select(m => new ChatTurn(m.Role, m.Content.Length > 2000 ? m.Content[..2000] : m.Content))
            .ToList();
        while (turns.Count > 0 && turns[0].Role != "user") turns.RemoveAt(0);
        if (turns.Count == 0 || turns[^1].Role != "user")
            return BadRequest(new { error = "Tin nhắn không hợp lệ." });

        var staffId = int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : 0;
        var reply = await assistant.ChatAsync(turns, request.AllowActions, staffId, ct);
        return Json(new { reply = reply.Text, mode = reply.Mode, toolCalls = reply.ToolCalls });
    }
}
