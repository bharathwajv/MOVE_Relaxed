using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Anthropic;
using Niro.AI.Agent;
using Niro.AI.Tools;
using AnthropicTool = Anthropic.Tool;
using NiroTool = Niro.AI.Tools.Tool;

namespace Niro.AI.Anthropic;

/// <summary>Maps neutral history, tools and usage to and from Anthropic Messages API types.</summary>
internal static class AnthropicMapping
{
    /// <summary><see cref="AgentRunOptions.Extra"/> key: <c>"true"</c> sets <c>disable_parallel_tool_use</c>.</summary>
    internal const string DisableParallelToolUseKey = "disableParallelToolUse";

    private static readonly JsonElement EmptyObject = JsonDocument.Parse("{}").RootElement.Clone();

    /// <summary>
    /// Builds the request messages. Consecutive messages with the same Anthropic role are merged into one message, so
    /// the tool results of one assistant turn become a single user message of <c>tool_result</c> blocks. With
    /// <paramref name="includeToolMessages"/> false, tool results and tool calls are dropped (only text is kept).
    /// Empty text is skipped because the API rejects empty text blocks.
    /// </summary>
    public static List<InputMessage> ToMessages(IEnumerable<ChatMessage> history, bool includeToolMessages = true)
    {
        var messages = new List<InputMessage>();

        foreach (var message in history)
        {
            switch (message.Role)
            {
                case ChatRole.User when !string.IsNullOrEmpty(message.Content):
                    Append(messages, InputMessageRole.User, new RequestTextBlock { Text = message.Content });
                    break;

                case ChatRole.Assistant:
                    if (!string.IsNullOrEmpty(message.Content))
                        Append(messages, InputMessageRole.Assistant, new RequestTextBlock { Text = message.Content });
                    if (includeToolMessages && message.HasToolCalls)
                        foreach (var call in message.ToolCalls!)
                            Append(messages, InputMessageRole.Assistant, new RequestToolUseBlock
                            {
                                Id = call.Id,
                                Name = call.Name,
                                Input = ParseArguments(call.ArgumentsJson)
                            });
                    break;

                case ChatRole.Tool when includeToolMessages:
                    Append(messages, InputMessageRole.User, new RequestToolResultBlock
                    {
                        ToolUseId = message.ToolCallId ?? string.Empty,
                        Content = message.Content ?? string.Empty
                    });
                    break;
            }
        }

        return messages;
    }

    public static AnthropicTool ToTool(NiroTool tool) => new()
    {
        Name = tool.Name,
        Description = tool.Description,
        InputSchema = ToInputSchema(tool.ParametersToJsonNode())
    };

    /// <summary>Anthropic requires an object schema with <c>properties</c>.</summary>
    public static JsonElement ToInputSchema(JsonNode schema)
    {
        if (schema is JsonObject obj) obj["properties"] ??= new JsonObject();
        return JsonSerializer.SerializeToElement(schema);
    }

    public static IReadOnlyList<ToolCall> ToToolCalls(Message message) =>
        message.Content
            .Where(b => b.IsToolUse)
            .Select(b => new ToolCall(b.ToolUse!.Id ?? string.Empty, b.ToolUse.Name, InputToJson(b.ToolUse.Input)))
            .ToList();

    public static string? GetText(Message message)
    {
        var texts = message.Content.Where(b => b.IsText).Select(b => b.Text!.Text).ToList();
        if (texts.Count == 0) return null;
        if (texts.Count == 1) return texts[0];

        var sb = new StringBuilder();
        foreach (var text in texts) sb.Append(text);
        return sb.ToString();
    }

    /// <summary>
    /// Anthropic's <c>input_tokens</c> excludes cached tokens, so input = input + cache read + cache creation
    /// (the core convention) and cached = cache read.
    /// </summary>
    public static (int Input, int Cached, int Output) GetUsage(Message message)
    {
        if (message.Usage is not { } usage) return (0, 0, 0);
        var cacheRead = usage.CacheReadInputTokens ?? 0;
        var cacheCreation = usage.CacheCreationInputTokens ?? 0;
        return (usage.InputTokens + cacheRead + cacheCreation, cacheRead, usage.OutputTokens);
    }

    public static string? ToFinishReason(StopReason? reason) => reason switch
    {
        null => null,
        StopReason.EndTurn => "end_turn",
        StopReason.MaxTokens => "max_tokens",
        StopReason.PauseTurn => "pause_turn",
        StopReason.Refusal => "refusal",
        StopReason.StopSequence => "stop_sequence",
        StopReason.ToolUse => "tool_use",
        _ => reason.ToString()
    };

    public static string InputToJson(object? input) => input switch
    {
        null => "{}",
        JsonElement { ValueKind: JsonValueKind.Undefined or JsonValueKind.Null } => "{}",
        JsonElement element => element.GetRawText(),
        JsonNode node => node.ToJsonString(),
        string json => json,
        _ => JsonSerializer.Serialize(input)
    };

    /// <summary>
    /// Sends <c>temperature</c> only when configured (some newer models reject it; the SDK marks it deprecated).
    /// Widened via decimal so 0.7f is sent as 0.7, not 0.699999988.
    /// </summary>
    public static void SetTemperature(CreateMessageParams request, float? temperature)
    {
        if (temperature is not { } value) return;
#pragma warning disable CS0618
        request.Temperature = (double)(decimal)value;
#pragma warning restore CS0618
    }

    public static bool IsTrue(IReadOnlyDictionary<string, string>? extra, string key) =>
        extra.TryGetExtra<bool>(key, out var value) && value;

    /// <summary>Tool arguments must be a JSON object; anything else (including invalid JSON) is sent as <c>{}</c>.</summary>
    private static JsonElement ParseArguments(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return EmptyObject;
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.ValueKind == JsonValueKind.Object ? doc.RootElement.Clone() : EmptyObject;
        }
        catch (JsonException)
        {
            return EmptyObject;
        }
    }

    private static void Append(List<InputMessage> messages, InputMessageRole role, InputContentBlock block)
    {
        if (messages.Count > 0 && messages[^1].Role == role && messages[^1].Content.IsValue2)
        {
            messages[^1].Content.Value2!.Add(block);
            return;
        }

        messages.Add(new InputMessage { Role = role, Content = new List<InputContentBlock> { block } });
    }
}
