using AXChatbot.Application.DTOs;
using AXChatbot.Domain.Enums;
using AXChatbot.Domain.Interfaces;

namespace AXChatbot.Application.Services;

public class UserAdminService(IUserRepository userRepo, AuthService authService)
{
    public async Task<List<UserDto>> GetAllAsync(CancellationToken ct = default)
    {
        var users = await userRepo.GetAllAsync(ct);
        return users.Select(u => new UserDto(u.Id, u.Username, u.Email, u.FullName, u.Role, u.IsActive, u.CreatedAt)).ToList();
    }

    public async Task<UserDto?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var user = await userRepo.GetByIdAsync(id, ct);
        return user is null ? null : new UserDto(user.Id, user.Username, user.Email, user.FullName, user.Role, user.IsActive, user.CreatedAt);
    }

    public async Task<UserDto> CreateAsync(CreateUserRequest req, Guid createdBy, CancellationToken ct = default)
    {
        return await authService.CreateUserAsync(req, createdBy, ct);
    }

    public async Task<bool> SetActiveAsync(Guid id, bool active, CancellationToken ct = default)
    {
        var user = await userRepo.GetByIdAsync(id, ct);
        if (user is null) return false;
        user.IsActive = active;
        await userRepo.UpdateAsync(user, ct);
        return true;
    }

    public async Task<bool> SetRoleAsync(Guid id, UserRole role, CancellationToken ct = default)
    {
        var user = await userRepo.GetByIdAsync(id, ct);
        if (user is null) return false;
        user.Role = role;
        await userRepo.UpdateAsync(user, ct);
        return true;
    }

    public async Task<bool> ResetPasswordAsync(Guid id, ResetPasswordRequest req, CancellationToken ct = default)
    {
        var user = await userRepo.GetByIdAsync(id, ct);
        if (user is null) return false;
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.NewPassword);
        await userRepo.UpdateAsync(user, ct);
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        return await userRepo.DeleteAsync(id, ct);
    }
}

