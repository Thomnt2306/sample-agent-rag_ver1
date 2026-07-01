using AXChatbot.Domain.Enums;
using System.Text.Json.Serialization;
using System.Text.Json.Nodes;

namespace AXChatbot.Application.DTOs;

// ── Session DTOs ─────────────────────────────────────────────────────────────

public record SessionDto(
    Guid Id,
    string Title,
    SessionStatus Status,
    Guid? LLMConfigId,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public record SessionDetailDto(
    Guid Id,
    string Title,
    SessionStatus Status,
    Guid? LLMConfigId,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    List<MessageDto> Messages);

public record CreateSessionRequest(string Title = "New Chat", Guid? LLMConfigId = null);

public record UpdateSessionRequest(string? Title = null, Guid? LLMConfigId = null);

// ── Message DTOs ─────────────────────────────────────────────────────────────

public record MessageDto(
    Guid Id,
    string Role,
    string Content,
    [property: JsonPropertyName("tool_calls")] JsonNode? ToolCalls,
    [property: JsonPropertyName("tool_name")] string? ToolName,
    DateTime CreatedAt);

public record SendMessageRequest(string Message);

// ── Auth DTOs ────────────────────────────────────────────────────────────────

/// <summary>Direct login request — username (or email) + password.</summary>
public record LoginRequest(string Username, string Password,string mode="local");

public record LoginResponse(string AccessToken, string ExternalAccessToken, string RefreshToken, int ExpiresIn);

public record RefreshTokenRequest(string RefreshToken);

public record SsoCallbackRequest(string Token);

// ── User DTOs ────────────────────────────────────────────────────────────────

public record UserDto(Guid Id, string Username, string? Email, string? FullName, UserRole Role, bool IsActive, DateTime CreatedAt);

/// <summary>Create user request — email is optional when provisioning from SSO/remote.</summary>
public record CreateUserRequest(string Username, string Password, UserRole Role = UserRole.User, string? Email = null, string? FullName = null);

public record ResetPasswordRequest(string NewPassword);

public record UpdateUserRoleRequest(UserRole Role);

// ── LLMConfig DTOs ───────────────────────────────────────────────────────────

public record LLMConfigDto(
    Guid Id,
    string Name,
    string BaseUrl,
    string Model,
    string ApiKeyMasked,
    float Temperature,
    int MaxTokens,
    bool IsDefault,
    Guid CreatedBy,
    DateTime CreatedAt);

public record CreateLLMConfigRequest(
    string Name,
    string BaseUrl,
    string Model,
    string ApiKey,
    float Temperature = 0.3f,
    int MaxTokens = 2048);

public record UpdateLLMConfigRequest(
    string? Name = null,
    string? BaseUrl = null,
    string? Model = null,
    string? ApiKey = null,
    float? Temperature = null,
    int? MaxTokens = null);
