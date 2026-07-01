using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using AXChatbot.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace AXChatbot.Infrastructure.ExternalServices;

public class AgentHttpClient(HttpClient httpClient, ILogger<AgentHttpClient> logger) : IAgentClient
{
    public async IAsyncEnumerable<string> StreamAsync(
        AgentChatRequest request,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        var payload = JsonSerializer.Serialize(new
        {
            messages = request.Messages.Select(m => new { role = m.Role, content = m.Content }),
            llm_config = new
            {
                base_url = request.LLMConfig.BaseUrl,
                api_key = request.LLMConfig.ApiKey,
                model = request.LLMConfig.Model,
                temperature = request.LLMConfig.Temperature,
                max_tokens = request.LLMConfig.MaxTokens,
            },
            max_iterations = request.MaxIterations,
            bearer_token = request.BearerToken,
        });

        var content = new StringContent(payload, Encoding.UTF8, "application/json");

        HttpResponseMessage? response = null;
        string? errorChunk = null;
        try
        {
            // Không gọi PostAsync để tránh buffer toàn bộ response vào memory, 
            // làm cho agent không thể stream được và người dùng không thể nhìn thấy từng từ (word by word) mà phải đợi đến khi agent trả lời xong mới thấy gì cả.
            // thay vào đó dùng SendAsync với ResponseHeadersRead
            // response = await httpClient.PostAsync("/chat", content, ct);
            // response.EnsureSuccessStatusCode();

            var httpRequest = new HttpRequestMessage(
                            HttpMethod.Post,
                            "/chat")
                            {
                                Content = content
                            };

            response = await httpClient.SendAsync(
                httpRequest,
                HttpCompletionOption.ResponseHeadersRead,
                ct);

            response.EnsureSuccessStatusCode();

        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to call agent");
            errorChunk = JsonSerializer.Serialize(new { type = "error", message = "Agent unavailable" });
        }

        if (errorChunk is not null)
        {
            yield return errorChunk;
            yield break;
        }

        await using var stream = await response!.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream);

        while (!reader.EndOfStream && !ct.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync(ct);
            if (line is null) break;
            if (line.StartsWith("data: "))
                yield return line[6..];
        }
    }
}
