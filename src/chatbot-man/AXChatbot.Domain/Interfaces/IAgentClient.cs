namespace AXChatbot.Domain.Interfaces;

/// <summary>
/// Contract for the AI agent HTTP client — calls chatbot-agent SSE endpoint.
/// </summary>
public interface IAgentClient
{
    IAsyncEnumerable<string> StreamAsync(
        AgentChatRequest request,
        CancellationToken ct = default);
}

public record AgentChatRequest(
    List<AgentMessage> Messages,
    AgentLLMConfig LLMConfig,
    int MaxIterations = 10,
    string? BearerToken = null);

public record AgentMessage(string Role, string Content);

public record AgentLLMConfig(
    string BaseUrl,
    string ApiKey,
    string Model,
    float Temperature,
    int MaxTokens);
