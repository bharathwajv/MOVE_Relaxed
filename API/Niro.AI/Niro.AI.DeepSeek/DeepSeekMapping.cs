using System.Text.Json;
using System.Text.Json.Nodes;
using DeepSeek.Core;
using Niro.AI;
using DeepSeek.Core.Models;
using Niro.AI.Agent;
using Niro.AI.Tools;
using DeepSeekMessage = DeepSeek.Core.Models.Message;
using DeepSeekTool = DeepSeek.Core.Models.Tool;
using NiroTool = Niro.AI.Tools.Tool;

namespace Niro.AI.DeepSeek;

/// <summary>Maps neutral history, tools and usage to and from DeepSeek Chat Completions types.</summary>
internal static class DeepSeekMapping
{
    /// <summary><see cref="AgentRunOptions.Extra"/> key: <c>enabled</c> or <c>disabled</c>.</summary>
    internal const string ThinkingKey = "thinking";

    /// <summary><see cref="AgentRunOptions.Extra"/> key: <c>none</c>, <c>high</c> or <c>max</c>.</summary>
    internal const string ReasoningEffortKey = "reasoningEffort";

    /// <summary>Round-trips <c>reasoning_content</c>. Required on assistant tool-call messages while thinking is on.</summary>
    internal const string ReasoningContentKey = ProviderIds.DeepSeek + ":reasoningContent";

    /// <summary>
    /// Builds the request messages: system instructions first, then history. With <paramref name="includeToolMessages"/>
    /// false, tool results and tool-call-only assistant messages are dropped.
    /// </summary>
    public static List<DeepSeekMessage> ToMessages(
        IEnumerable<ChatMessage> history, string? instructions, bool includeToolMessages = true)
    {
        var messages = new List<DeepSeekMessage>();
        if (!string.IsNullOrWhiteSpace(instructions))
            messages.Add(DeepSeekMessage.NewSystemMessage(instructions));

        foreach (var message in history)
        {
            switch (message.Role)
            {
                case ChatRole.User:
                    messages.Add(DeepSeekMessage.NewUserMessage(message.Content ?? string.Empty));
                    break;

                case ChatRole.Assistant when message.HasToolCalls:
                    if (includeToolMessages)
                        messages.Add(ToAssistantToolCallMessage(message));
                    else if (!string.IsNullOrEmpty(message.Content))
                        messages.Add(DeepSeekMessage.NewAssistantMessage(message.Content));
                    break;

                case ChatRole.Assistant:
                    messages.Add(DeepSeekMessage.NewAssistantMessage(message.Content ?? string.Empty));
                    break;

                case ChatRole.Tool when includeToolMessages:
                    messages.Add(DeepSeekMessage.NewToolMessage(message.Content ?? string.Empty, message.ToolCallId ?? string.Empty));
                    break;
            }
        }

        return messages;
    }

    public static DeepSeekTool ToTool(NiroTool tool)
    {
        var parameters = tool.ParametersToJsonNode();
        parameters["properties"] ??= new JsonObject();
        return new DeepSeekTool
        {
            Function = new RequestFunction
            {
                Name = tool.Name,
                Description = tool.Description ?? string.Empty,
                Parameters = parameters
            }
        };
    }

    public static IReadOnlyList<ToolCall> ToToolCalls(DeepSeekMessage? message) =>
        message?.ToolCalls?
            .Select(call => new ToolCall(
                call.Id ?? string.Empty,
                call.Function?.Name ?? string.Empty,
                string.IsNullOrWhiteSpace(call.Function?.Arguments) ? "{}" : call.Function.Arguments))
            .ToList()
        ?? [];

    public static string? GetText(DeepSeekMessage? message)
    {
        if (message is null) return null;
        var text = message.GetTextContent();
        return string.IsNullOrEmpty(text) ? null : text;
    }

    /// <summary>
    /// DeepSeek's <c>prompt_tokens</c> already includes cache hits. Cached is <c>prompt_tokens_details.cached_tokens</c>
    /// when present, otherwise <c>prompt_cache_hit_tokens</c>. Completion tokens include reasoning tokens.
    /// </summary>
    public static (int Input, int Cached, int Output) GetUsage(ChatResponse? response)
    {
        if (response?.Usage is not { } usage) return (0, 0, 0);
        var cached = usage.Details?.CachedTokens ?? 0;
        if (cached == 0) cached = usage.PromptCacheHitTokens;
        return (usage.PromptTokens, cached, usage.CompletionTokens);
    }

    public static Dictionary<string, string>? ToMetadata(DeepSeekMessage? message)
    {
        if (string.IsNullOrEmpty(message?.ReasoningContent)) return null;
        return new Dictionary<string, string> { [ReasoningContentKey] = message.ReasoningContent };
    }

    /// <summary>Sends <c>temperature</c> only when configured. Widened via decimal so 0.7f is sent as 0.7.</summary>
    public static void SetTemperature(ChatRequest request, float? temperature)
    {
        if (temperature is not { } value) return;
        request.Temperature = (double)(decimal)value;
    }

    /// <summary>Applies <see cref="ThinkingKey"/> and <see cref="ReasoningEffortKey"/>. Unset keys are left to the API default.</summary>
    public static void ApplyExtras(ChatRequest request, IReadOnlyDictionary<string, string>? extra)
    {
        if (extra.GetExtra(ThinkingKey) is { } thinking)
            request.Thinking = new Thinking { Type = thinking.ToLowerInvariant() };

        if (extra.GetExtra(ReasoningEffortKey) is { } effort)
            request.ReasoningEffort = effort.ToLowerInvariant();
    }

    public static ChatResponse RequireResponse(DeepSeekClient client, ChatResponse? response)
    {
        if (response is not null) return response;
        throw new InvalidOperationException(string.IsNullOrWhiteSpace(client.ErrorMsg)
            ? "DeepSeek returned an empty response."
            : client.ErrorMsg);
    }

    private static DeepSeekMessage ToAssistantToolCallMessage(ChatMessage message)
    {
        var assistant = new DeepSeekMessage
        {
            Role = "assistant",
            Content = message.Content ?? string.Empty,
            ToolCalls = message.ToolCalls!.Select((call, index) => new ToolCalls
            {
                Index = index,
                Id = call.Id,
                Type = "function",
                Function = new ToolCalls.ToolCallsFunction
                {
                    Name = call.Name,
                    Arguments = string.IsNullOrWhiteSpace(call.ArgumentsJson) ? "{}" : call.ArgumentsJson
                }
            }).ToList()
        };

        if (message.Metadata is not null
            && message.Metadata.TryGetValue(ReasoningContentKey, out var reasoning)
            && reasoning is not null)
            assistant.ReasoningContent = reasoning;

        return assistant;
    }
}
