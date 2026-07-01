using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AXChatbot.Application.DTOs;
using AXChatbot.Domain.Entities;
using AXChatbot.Domain.Enums;
using AXChatbot.Domain.Interfaces;

namespace AXChatbot.Application.Services;

public class ChatService(
    ISessionRepository sessionRepo,
    IMessageRepository messageRepo,
    IAgentClient agentClient,
    LLMConfigService llmConfigService,
    SessionService sessionService)
{
    public async IAsyncEnumerable<string> StreamAsync(
        Guid sessionId,
        Guid userId,
        SendMessageRequest req,
        string? bearerToken = null,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        // Load session
        var session = await sessionRepo.GetByIdAsync(sessionId, userId, ct)
            ?? throw new KeyNotFoundException("Session not found");

        // Persist user message
        var userMsg = new Message
        {
            SessionId = sessionId,
            Role = MessageRole.User,
            Content = req.Message,
        };
        await messageRepo.CreateAsync(userMsg, ct);
        await sessionService.AutoTitleAsync(sessionId, req.Message, ct);

        // Load config + decrypt key
        var (llmConfig, apiKey) = await llmConfigService.GetConfigWithKeyAsync(session.LLMConfigId, ct);
        if (llmConfig is null || apiKey is null)
            throw new InvalidOperationException("No LLM config found");

        // Build history for agent
        var history = await messageRepo.GetBySessionIdAsync(sessionId, ct);
        var agentMessages = history
            .Where(m => m.Role is MessageRole.User or MessageRole.Assistant)
            .Select(m => new AgentMessage(m.Role.ToString().ToLowerInvariant(), m.Content))
            .ToList();

        var agentReq = new AgentChatRequest(
            agentMessages,
            new AgentLLMConfig(llmConfig.BaseUrl, apiKey, llmConfig.Model, llmConfig.Temperature, llmConfig.MaxTokens),
            BearerToken: bearerToken);

        // Stream from agent, collect assistant reply and tool calls
        var assistantContent = new StringBuilder();
        var toolCallsList = new JsonArray();
        JsonObject? pendingToolCall = null;

        await foreach (var chunk in agentClient.StreamAsync(agentReq, ct))
        {
            bool isDoneEvent = false;

            // Parse event to collect content for persistence
            try
            {
                var node = JsonNode.Parse(chunk);
                if (node is JsonObject evt)
                {
                    var type = evt["type"]?.GetValue<string>();
                    if (type == "token")
                    {
                        var content = evt["content"]?.GetValue<string>();
                        if (content != null)
                        {
                            assistantContent.Append(content);
                        }
                    }
                    else if (type == "tool_call")
                    {
                        var toolName = evt["tool"]?.GetValue<string>();
                        var args = evt["args"];
                        pendingToolCall = new JsonObject
                        {
                            ["tool"] = toolName,
                            ["args"] = args?.DeepClone()
                        };
                        toolCallsList.Add(pendingToolCall);
                    }
                    else if (type == "tool_result")
                    {
                        var toolName = evt["tool"]?.GetValue<string>();
                        if (pendingToolCall != null && pendingToolCall["tool"]?.GetValue<string>() == toolName)
                        {
                            var result = evt["result"];
                            pendingToolCall["result"] = result?.DeepClone();
                        }
                    }
                    else if (type == "done")
                    {
                        isDoneEvent = true;
                    }
                }
            }
            catch { /* non-JSON chunk, skip */ }

            // Only yield the chunk if it is not the done event from the chatbot-agent
            if (!isDoneEvent)
            {
                yield return chunk;
            }
        }

        // Persist assistant message
        var assistantMsg = new Message
        {
            SessionId = sessionId,
            Role = MessageRole.Assistant,
            Content = assistantContent.ToString(),
            ToolCallsJson = toolCallsList.Count > 0 ? toolCallsList.ToJsonString() : null,
        };
        await messageRepo.CreateAsync(assistantMsg, ct);
        await sessionRepo.TouchAsync(sessionId, ct);

        // Yield final "done" event containing the real database message ID
        var finalDoneEvent = JsonSerializer.Serialize(new
        {
            type = "done",
            message_id = assistantMsg.Id
        });
        yield return finalDoneEvent;
    }
}
