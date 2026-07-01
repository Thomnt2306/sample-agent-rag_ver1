using AXChatbot.Application.DTOs;
using AXChatbot.Domain.Entities;
using AXChatbot.Domain.Interfaces;
using Microsoft.Extensions.Configuration;

namespace AXChatbot.Application.Services;

public class LLMConfigService(ILLMConfigRepository configRepo)
{
    public async Task<List<LLMConfigDto>> GetAllAsync(CancellationToken ct = default)
    {
        var configs = await configRepo.GetAllAsync(ct);
        return configs.Select(ToDto).ToList();
    }

    public async Task<LLMConfigDto?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var c = await configRepo.GetByIdAsync(id, ct);
        return c is null ? null : ToDto(c);
    }

    public async Task<LLMConfigDto> CreateAsync(CreateLLMConfigRequest req, Guid createdBy, CancellationToken ct = default)
    {
        var config = new LLMConfig
        {
            Name = req.Name,
            BaseUrl = req.BaseUrl,
            Model = req.Model,
            ApiKeyEncrypted = EncryptApiKey(req.ApiKey),
            Temperature = req.Temperature,
            MaxTokens = req.MaxTokens,
            CreatedBy = createdBy,
        };
        var created = await configRepo.CreateAsync(config, ct);
        return ToDto(created);
    }

    public async Task<LLMConfigDto?> UpdateAsync(Guid id, UpdateLLMConfigRequest req, CancellationToken ct = default)
    {
        var config = await configRepo.GetByIdAsync(id, ct);
        if (config is null) return null;
        if (req.Name is not null) config.Name = req.Name;
        if (req.BaseUrl is not null) config.BaseUrl = req.BaseUrl;
        if (req.Model is not null) config.Model = req.Model;
        if (req.ApiKey is not null) config.ApiKeyEncrypted = EncryptApiKey(req.ApiKey);
        if (req.Temperature is not null) config.Temperature = req.Temperature.Value;
        if (req.MaxTokens is not null) config.MaxTokens = req.MaxTokens.Value;
        var updated = await configRepo.UpdateAsync(config, ct);
        return updated is null ? null : ToDto(updated);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var config = await configRepo.GetByIdAsync(id, ct);
        if (config is null) return false;
        if (config.IsDefault) throw new InvalidOperationException("Cannot delete default LLM config");
        return await configRepo.DeleteAsync(id, ct);
    }

    public async Task SetDefaultAsync(Guid id, CancellationToken ct = default)
    {
        await configRepo.SetDefaultAsync(id, ct);
    }

    /// <summary>Returns decrypted API key for use in agent requests.</summary>
    public async Task<string?> GetDecryptedApiKeyAsync(Guid id, CancellationToken ct = default)
    {
        var c = await configRepo.GetByIdAsync(id, ct);
        return c is null ? null : DecryptApiKey(c.ApiKeyEncrypted);
    }

    public async Task<(LLMConfig? config, string? apiKey)> GetConfigWithKeyAsync(Guid? configId, CancellationToken ct = default)
    {
        LLMConfig? cfg;
        if (configId.HasValue)
            cfg = await configRepo.GetByIdAsync(configId.Value, ct);
        else
            cfg = await configRepo.GetDefaultAsync(ct);

        if (cfg is null) return (null, null);
        return (cfg, DecryptApiKey(cfg.ApiKeyEncrypted));
    }

    // Simple Base64 "encryption" — replace with proper AES/Data Protection in production
    private static string EncryptApiKey(string apiKey) =>
        Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(apiKey));

    private static string DecryptApiKey(string encrypted)
    {
        try { return System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(encrypted)); }
        catch { return encrypted; }
    }

    private static string MaskApiKey(string encrypted)
    {
        var key = DecryptApiKey(encrypted);
        if (key.Length <= 8) return new string('*', key.Length);
        return key[..4] + new string('*', key.Length - 8) + key[^4..];
    }

    private static LLMConfigDto ToDto(LLMConfig c) =>
        new(c.Id, c.Name, c.BaseUrl, c.Model, MaskApiKey(c.ApiKeyEncrypted),
            c.Temperature, c.MaxTokens, c.IsDefault, c.CreatedBy, c.CreatedAt);
}
