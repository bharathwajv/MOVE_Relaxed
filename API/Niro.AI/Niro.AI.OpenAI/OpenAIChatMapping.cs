using System.Text;
using System.Text.Json.Nodes;
using Niro.AI.Agent;
using Niro.AI.Tools;
using OpenAI.Chat;
using NiroChatMessage = Niro.AI.Agent.ChatMessage;
using OpenAIChatMessage = OpenAI.Chat.ChatMessage;

namespace Niro.AI.OpenAI;

/// <summary>Maps neutral history, tools and usage to and from OpenAI Chat Completions types.</summary>
internal static class OpenAIChatMapping
{
    /// <summary><see cref="AgentRunOptions.Extra"/> / <c>ChatCompletionRequest.Extra</c> keys read by the OpenAI provider.</summary>
    internal const string ReasoningEffortKey = "reasoningEffort";
    internal const string ParallelToolCallsKey = "parallelToolCalls";
    internal const string EndUserIdKey = "endUserId";

    /// <summary>
    /// Builds the request messages: system instructions first, then history. With <paramref name="includeToolMessages"/>
    /// false, tool results and tool-call-only assistant messages are dropped (OpenAI rejects orphaned tool messages).
    /// </summary>
    public static List<OpenAIChatMessage> ToMessages(
        IEnumerable<NiroChatMessage> history, string? instructions, bool includeToolMessages = true)
    {
        var messages = new List<OpenAIChatMessage>();
        if (!string.IsNullOrWhiteSpace(instructions)) messages.Add(new SystemChatMessage(instructions));

        foreach (var message in history)
        {
            switch (message.Role)
            {
                case ChatRole.User:
                    messages.Add(new UserChatMessage(message.Content ?? string.Empty));
                    break;

                case ChatRole.Assistant when message.HasToolCalls:
                    if (includeToolMessages)
                        messages.Add(ToAssistantToolCallMessage(message));
                    else if (!string.IsNullOrEmpty(message.Content))
                        messages.Add(new AssistantChatMessage(message.Content));
                    break;

                case ChatRole.Assistant:
                    messages.Add(new AssistantChatMessage(message.Content ?? string.Empty));
                    break;

                case ChatRole.Tool when includeToolMessages:
                    messages.Add(new ToolChatMessage(message.ToolCallId ?? string.Empty, message.Content ?? string.Empty));
                    break;
            }
        }

        return messages;
    }

    public static ChatTool ToChatTool(Tool tool)
    {
        var parameters = tool.ParametersToJsonNode();
        parameters["properties"] ??= new JsonObject();
        return ChatTool.CreateFunctionTool(tool.Name, tool.Description, BinaryData.FromString(parameters.ToJsonString()));
    }

    public static IReadOnlyList<ToolCall> ToToolCalls(ChatCompletion completion) =>
        completion.ToolCalls
            .Where(c => c.Kind == ChatToolCallKind.Function)
            .Select(c => new ToolCall(c.Id ?? string.Empty, c.FunctionName, c.FunctionArguments?.ToString() ?? "{}"))
            .ToList();

    public static string? GetText(ChatCompletion completion)
    {
        if (completion.Content is not { Count: > 0 } parts) return null;
        if (parts.Count == 1) return parts[0].Text;

        var sb = new StringBuilder();
        foreach (var part in parts.Where(p => p.Kind == ChatMessageContentPartKind.Text)) sb.Append(part.Text);
        return sb.ToString();
    }

    /// <summary>OpenAI's input count already includes cached tokens, matching the core convention.</summary>
    public static (int Input, int Cached, int Output) GetUsage(ChatCompletion completion) =>
        completion.Usage is { } usage
            ? (usage.InputTokenCount, usage.InputTokenDetails?.CachedTokenCount ?? 0, usage.OutputTokenCount)
            : (0, 0, 0);

    public static string ToFinishReason(ChatFinishReason reason) => reason switch
    {
        ChatFinishReason.Stop => "stop",
        ChatFinishReason.Length => "length",
        ChatFinishReason.ContentFilter => "content_filter",
        ChatFinishReason.ToolCalls => "tool_calls",
        ChatFinishReason.FunctionCall => "function_call",
        _ => reason.ToString()
    };

    /// <summary>Applies <see cref="ReasoningEffortKey"/>, <see cref="ParallelToolCallsKey"/> and <see cref="EndUserIdKey"/> extras.</summary>
    public static void ApplyExtras(ChatCompletionOptions options, IReadOnlyDictionary<string, string>? extra, bool hasTools)
    {
        if (extra is null) return;

        if (extra.GetExtra(ReasoningEffortKey) is { } effort)
        {
#pragma warning disable OPENAI001 // ReasoningEffortLevel is marked experimental in OpenAI 2.x.
            options.ReasoningEffortLevel = new ChatReasoningEffortLevel(effort.ToLowerInvariant());
#pragma warning restore OPENAI001
        }

        if (hasTools && extra.TryGetExtra<bool>(ParallelToolCallsKey, out var allow))
            options.AllowParallelToolCalls = allow;

        if (extra.GetExtra(EndUserIdKey) is { } user) options.EndUserId = user;
    }

    private static AssistantChatMessage ToAssistantToolCallMessage(NiroChatMessage message)
    {
        var assistant = new AssistantChatMessage(message.ToolCalls!.Select(c =>
            ChatToolCall.CreateFunctionToolCall(c.Id, c.Name,
                BinaryData.FromString(string.IsNullOrWhiteSpace(c.ArgumentsJson) ? "{}" : c.ArgumentsJson))));
        if (!string.IsNullOrEmpty(message.Content)) assistant.Content.Add(ChatMessageContentPart.CreateTextPart(message.Content));
        return assistant;
    }
}
