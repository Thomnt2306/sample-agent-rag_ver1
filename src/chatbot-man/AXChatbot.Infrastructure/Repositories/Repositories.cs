using AXChatbot.Domain.Entities;
using AXChatbot.Domain.Interfaces;
using AXChatbot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AXChatbot.Infrastructure.Repositories;

public class UserRepository(ChatbotDbContext db) : IUserRepository
{
    public Task<AppUser?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<AppUser?> GetByEmailAsync(string? email, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(email)) return Task.FromResult<AppUser?>(null);
        var lower = email.ToLowerInvariant();
        return db.Users.FirstOrDefaultAsync(u => u.Email == lower, ct);
    }

    public Task<AppUser?> GetByUsernameAsync(string username, CancellationToken ct = default)
    {
        var lower = username.ToLowerInvariant();
        return db.Users.FirstOrDefaultAsync(
            u => u.Username == lower || u.Email == lower,
            ct);
    }

    public Task<AppUser?> GetByUsernameOnlyAsync(string username, CancellationToken ct = default)
    {
        var lower = username.ToLowerInvariant();
        return db.Users.FirstOrDefaultAsync(u => u.Username == lower, ct);
    }

    public Task<List<AppUser>> GetAllAsync(CancellationToken ct = default) =>
        db.Users.OrderBy(u => u.Username).ToListAsync(ct);

    public async Task<AppUser> CreateAsync(AppUser user, CancellationToken ct = default)
    {
        if (!string.IsNullOrWhiteSpace(user.Email))
            user.Email = user.Email.ToLowerInvariant();
        if (!string.IsNullOrWhiteSpace(user.Username))
            user.Username = user.Username.ToLowerInvariant();
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        return user;
    }

    public async Task<AppUser?> UpdateAsync(AppUser user, CancellationToken ct = default)
    {
        db.Users.Update(user);
        await db.SaveChangesAsync(ct);
        return user;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null) return false;
        db.Users.Remove(user);
        await db.SaveChangesAsync(ct);
        return true;
    }
}

public class SessionRepository(ChatbotDbContext db) : ISessionRepository
{
    public Task<Session?> GetByIdAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        db.Sessions
            .Include(s => s.LLMConfig)
            .FirstOrDefaultAsync(s => s.Id == id && s.UserId == userId, ct);

    public Task<Session?> GetByIdAdminAsync(Guid id, CancellationToken ct = default) =>
        db.Sessions.FirstOrDefaultAsync(s => s.Id == id, ct);

    public Task<List<Session>> GetByUserIdAsync(Guid userId, CancellationToken ct = default) =>
        db.Sessions
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.UpdatedAt)
            .ToListAsync(ct);

    public Task<List<Session>> GetAllAsync(CancellationToken ct = default) =>
        db.Sessions
            .Include(s => s.User)
            .OrderByDescending(s => s.UpdatedAt)
            .ToListAsync(ct);

    public async Task<Session> CreateAsync(Session session, CancellationToken ct = default)
    {
        db.Sessions.Add(session);
        await db.SaveChangesAsync(ct);
        return session;
    }

    public async Task<Session?> UpdateAsync(Session session, CancellationToken ct = default)
    {
        db.Sessions.Update(session);
        await db.SaveChangesAsync(ct);
        return session;
    }

    public async Task<bool> DeleteAsync(Guid id, Guid userId, CancellationToken ct = default)
    {
        var s = await db.Sessions.FirstOrDefaultAsync(s => s.Id == id && s.UserId == userId, ct);
        if (s is null) return false;
        db.Sessions.Remove(s);
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task TouchAsync(Guid id, CancellationToken ct = default)
    {
        await db.Sessions.Where(s => s.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.UpdatedAt, DateTime.UtcNow), ct);
    }
}

public class MessageRepository(ChatbotDbContext db) : IMessageRepository
{
    public Task<List<Message>> GetBySessionIdAsync(Guid sessionId, CancellationToken ct = default) =>
        db.Messages
            .Where(m => m.SessionId == sessionId)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync(ct);

    public async Task<Message> CreateAsync(Message message, CancellationToken ct = default)
    {
        db.Messages.Add(message);
        await db.SaveChangesAsync(ct);
        return message;
    }

    public async Task DeleteBySessionIdAsync(Guid sessionId, CancellationToken ct = default)
    {
        await db.Messages.Where(m => m.SessionId == sessionId).ExecuteDeleteAsync(ct);
    }
}

public class LLMConfigRepository(ChatbotDbContext db) : ILLMConfigRepository
{
    public Task<LLMConfig?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.LLMConfigs.FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<LLMConfig?> GetDefaultAsync(CancellationToken ct = default) =>
        db.LLMConfigs.FirstOrDefaultAsync(c => c.IsDefault, ct);

    public Task<List<LLMConfig>> GetAllAsync(CancellationToken ct = default) =>
        db.LLMConfigs.OrderByDescending(c => c.IsDefault).ThenBy(c => c.Name).ToListAsync(ct);

    public async Task<LLMConfig> CreateAsync(LLMConfig config, CancellationToken ct = default)
    {
        db.LLMConfigs.Add(config);
        await db.SaveChangesAsync(ct);
        return config;
    }

    public async Task<LLMConfig?> UpdateAsync(LLMConfig config, CancellationToken ct = default)
    {
        db.LLMConfigs.Update(config);
        await db.SaveChangesAsync(ct);
        return config;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var c = await db.LLMConfigs.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) return false;
        db.LLMConfigs.Remove(c);
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task SetDefaultAsync(Guid id, CancellationToken ct = default)
    {
        await db.LLMConfigs.ExecuteUpdateAsync(c => c.SetProperty(x => x.IsDefault, false), ct);
        await db.LLMConfigs.Where(c => c.Id == id)
            .ExecuteUpdateAsync(c => c.SetProperty(x => x.IsDefault, true), ct);
    }
}

public class RefreshTokenRepository(ChatbotDbContext db) : IRefreshTokenRepository
{
    public Task<RefreshToken?> GetByTokenAsync(string token, CancellationToken ct = default) =>
        db.RefreshTokens.FirstOrDefaultAsync(t => t.Token == token, ct);

    public async Task<RefreshToken> CreateAsync(RefreshToken token, CancellationToken ct = default)
    {
        db.RefreshTokens.Add(token);
        await db.SaveChangesAsync(ct);
        return token;
    }

    public async Task RevokeAsync(string token, CancellationToken ct = default)
    {
        await db.RefreshTokens.Where(t => t.Token == token)
            .ExecuteUpdateAsync(t => t.SetProperty(x => x.IsRevoked, true), ct);
    }

    public async Task RevokeAllByUserAsync(Guid userId, CancellationToken ct = default)
    {
        await db.RefreshTokens.Where(t => t.UserId == userId && !t.IsRevoked)
            .ExecuteUpdateAsync(t => t.SetProperty(x => x.IsRevoked, true), ct);
    }
}

public class AuditLogRepository(ChatbotDbContext db) : IAuditLogRepository
{
    public async Task CreateAsync(AuditLog log, CancellationToken ct = default)
    {
        db.AuditLogs.Add(log);
        await db.SaveChangesAsync(ct);
    }

    public Task<List<AuditLog>> GetAllAsync(int page, int pageSize, CancellationToken ct = default) =>
        db.AuditLogs
            .OrderByDescending(l => l.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
}
