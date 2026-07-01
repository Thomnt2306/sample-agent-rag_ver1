using AXChatbot.Domain.Entities;

namespace AXChatbot.Domain.Interfaces;

public interface ISessionRepository
{
    Task<Session?> GetByIdAsync(Guid id, Guid userId, CancellationToken ct = default);
    Task<Session?> GetByIdAdminAsync(Guid id, CancellationToken ct = default);
    Task<List<Session>> GetByUserIdAsync(Guid userId, CancellationToken ct = default);
    Task<List<Session>> GetAllAsync(CancellationToken ct = default);
    Task<Session> CreateAsync(Session session, CancellationToken ct = default);
    Task<Session?> UpdateAsync(Session session, CancellationToken ct = default);
    Task<bool> DeleteAsync(Guid id, Guid userId, CancellationToken ct = default);
    Task TouchAsync(Guid id, CancellationToken ct = default);
}

public interface IMessageRepository
{
    Task<List<Message>> GetBySessionIdAsync(Guid sessionId, CancellationToken ct = default);
    Task<Message> CreateAsync(Message message, CancellationToken ct = default);
    Task DeleteBySessionIdAsync(Guid sessionId, CancellationToken ct = default);
}

public interface IUserRepository
{
    Task<AppUser?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<AppUser?> GetByEmailAsync(string? email, CancellationToken ct = default);
    Task<AppUser?> GetByUsernameAsync(string username, CancellationToken ct = default);
    Task<AppUser?> GetByUsernameOnlyAsync(string username, CancellationToken ct = default);
    Task<List<AppUser>> GetAllAsync(CancellationToken ct = default);
    Task<AppUser> CreateAsync(AppUser user, CancellationToken ct = default);
    Task<AppUser?> UpdateAsync(AppUser user, CancellationToken ct = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
}

public interface ILLMConfigRepository
{
    Task<LLMConfig?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<LLMConfig?> GetDefaultAsync(CancellationToken ct = default);
    Task<List<LLMConfig>> GetAllAsync(CancellationToken ct = default);
    Task<LLMConfig> CreateAsync(LLMConfig config, CancellationToken ct = default);
    Task<LLMConfig?> UpdateAsync(LLMConfig config, CancellationToken ct = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
    Task SetDefaultAsync(Guid id, CancellationToken ct = default);
}

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByTokenAsync(string token, CancellationToken ct = default);
    Task<RefreshToken> CreateAsync(RefreshToken token, CancellationToken ct = default);
    Task RevokeAsync(string token, CancellationToken ct = default);
    Task RevokeAllByUserAsync(Guid userId, CancellationToken ct = default);
}

public interface IAuditLogRepository
{
    Task CreateAsync(AuditLog log, CancellationToken ct = default);
    Task<List<AuditLog>> GetAllAsync(int page, int pageSize, CancellationToken ct = default);
}

/// <summary>Client for authenticating against an external DMS Engine (remote auth mode).</summary>
public interface IDmsAuthClient
{
    /// <summary>
    /// Calls the DMS Engine login endpoint and returns the access token on success, null on failure.
    /// </summary>
    Task<string?> GetAccessTokenAsync(string username, string password, CancellationToken ct = default);
}
