using AXChatbot.Application.DTOs;
using AXChatbot.Domain.Entities;
using AXChatbot.Domain.Interfaces;
using System.Text.Json.Nodes;

namespace AXChatbot.Application.Services;

public class SessionService(
    ISessionRepository sessionRepo,
    IMessageRepository messageRepo)
{
    public async Task<SessionDto> CreateAsync(Guid userId, CreateSessionRequest req, CancellationToken ct = default)
    {
        var session = new Session
        {
            UserId = userId,
            Title = req.Title,
            LLMConfigId = req.LLMConfigId,
        };
        var created = await sessionRepo.CreateAsync(session, ct);
        return ToDto(created);
    }

    public async Task<List<SessionDto>> GetByUserAsync(Guid userId, CancellationToken ct = default)
    {
        var sessions = await sessionRepo.GetByUserIdAsync(userId, ct);
        return sessions.Select(ToDto).ToList();
    }

    public async Task<SessionDetailDto?> GetByIdAsync(Guid id, Guid userId, CancellationToken ct = default)
    {
        var session = await sessionRepo.GetByIdAsync(id, userId, ct);
        if (session is null) return null;
        var messages = await messageRepo.GetBySessionIdAsync(id, ct);
        return new SessionDetailDto(
            session.Id,
            session.Title,
            session.Status,
            session.LLMConfigId,
            session.CreatedAt,
            session.UpdatedAt,
            messages.Select(m => new MessageDto(
                m.Id,
                m.Role.ToString().ToLowerInvariant(),
                m.Content,
                string.IsNullOrEmpty(m.ToolCallsJson) ? null : JsonNode.Parse(m.ToolCallsJson),
                m.ToolName,
                m.CreatedAt)).ToList());
    }

    public async Task<SessionDto?> UpdateAsync(Guid id, Guid userId, UpdateSessionRequest req, CancellationToken ct = default)
    {
        var session = await sessionRepo.GetByIdAsync(id, userId, ct);
        if (session is null) return null;
        if (req.Title is not null) session.Title = req.Title;
        if (req.LLMConfigId is not null) session.LLMConfigId = req.LLMConfigId;
        session.UpdatedAt = DateTime.UtcNow;
        var updated = await sessionRepo.UpdateAsync(session, ct);
        return updated is null ? null : ToDto(updated);
    }

    public async Task<bool> DeleteAsync(Guid id, Guid userId, CancellationToken ct = default)
    {
        await messageRepo.DeleteBySessionIdAsync(id, ct);
        return await sessionRepo.DeleteAsync(id, userId, ct);
    }

    public async Task AutoTitleAsync(Guid id, string firstMessage, CancellationToken ct = default)
    {
        var session = await sessionRepo.GetByIdAdminAsync(id, ct);
        if (session is null || session.Title != "New Chat") return;
        var words = firstMessage.Split(' ').Take(7);
        var title = string.Join(' ', words);
        if (title.Length > 60) title = title[..57] + "...";
        session.Title = title;
        session.UpdatedAt = DateTime.UtcNow;
        await sessionRepo.UpdateAsync(session, ct);
    }

    private static SessionDto ToDto(Session s) =>
        new(s.Id, s.Title, s.Status, s.LLMConfigId, s.CreatedAt, s.UpdatedAt);
}
