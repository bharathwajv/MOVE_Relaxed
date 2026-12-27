using System.Text;
using System.Text.Json;
using Google.GenAI.Types;
using Niro.AI.Agent;
using Niro.AI.Tools;
using NiroTool = Niro.AI.Tools.Tool;
using NiroToolCall = Niro.AI.Agent.ToolCall;

namespace Niro.AI.Gemini;

/// <summary>Maps the neutral history, tools and options to Google.GenAI types and responses back.</summary>
internal static class GeminiMapper
{
    public const string UserRole = "user";
    public const string ModelRole = "model";

    /// <summary>Base64 thought signature, on <see cref="NiroToolCall.Metadata"/> or the assistant message's metadata.</summary>
    public const string ThoughtSignatureKey = ProviderIds.Gemini + ":thoughtSignature";

    /// <summary>Set when Gemini supplied the function call id, so only ids Gemini knows are sent back.</summary>
    public const string FunctionCallIdKey = ProviderIds.Gemini + ":functionCallId";

    /// <summary><see cref="AgentRunOptions.Extra"/> / <see cref="Chat.ChatCompletionRequest.Extra"/> keys read by this provider.</summary>
    public const string ThinkingBudgetExtra = "thinkingBudget";
    public const string ThinkingLevelExtra = "thinkingLevel";

    private const string ToolOutputKey = "output";

    /// <summary>
    /// With <paramref name="includeToolMessages"/> false, tool results and function calls are dropped (only text is kept),
    /// as for calls that declare no tools.
    /// </summary>
    public static List<Content> ToContents(IReadOnlyList<ChatMessage> history, bool includeToolMessages = true)
    {
        var contents = new List<Content>();
        ChatRole? lastRole = null;
        var geminiCallIds = history
            .SelectMany(m => m.ToolCalls ?? [])
            .Where(c => c.Metadata?.ContainsKey(FunctionCallIdKey) == true)
            .Select(c => c.Id)
            .ToHashSet(StringComparer.Ordinal);

        foreach (var message in history)
        {
            var parts = message.Role switch
            {
                ChatRole.User => string.IsNullOrEmpty(message.Content) ? [] : [Part.FromText(message.Content)],
                ChatRole.Assistant => AssistantParts(message, includeToolMessages),
                ChatRole.Tool when includeToolMessages => [ToolResultPart(message, geminiCallIds)],
                _ => []
            };
            if (parts.Count == 0) continue;

            // Consecutive messages of the same kind share one Content (parallel tool results must be answered together).
            if (lastRole == message.Role && contents.Count > 0)
                contents[^1].Parts!.AddRange(parts);
            else
                contents.Add(new Content { Role = message.Role == ChatRole.Assistant ? ModelRole : UserRole, Parts = parts });
            lastRole = message.Role;
        }

        return contents;
    }

    public static Content? SystemInstruction(string? instructions) =>
        string.IsNullOrWhiteSpace(instructions) ? null : new Content { Parts = [Part.FromText(instructions)] };

    public static FunctionDeclaration ToFunctionDeclaration(NiroTool tool) => new()
    {
        Name = tool.Name,
        Description = tool.Description,
        ParametersJsonSchema = tool.ParametersToJsonNode()
    };

    public static ThinkingConfig? ThinkingConfig(IReadOnlyDictionary<string, string>? extra)
    {
        int? budget = extra.TryGetExtra<int>(ThinkingBudgetExtra, out var b) ? b : null;
        var level = extra.GetExtra(ThinkingLevelExtra);
        if (budget is null && level is null) return null;
        return new ThinkingConfig
        {
            ThinkingBudget = budget,
            ThinkingLevel = level is null ? default(ThinkingLevel?) : ThinkingLevel.FromString(level.ToUpperInvariant())
        };
    }

    public static ModelTurn ToModelTurn(GenerateContentResponse response)
    {
        var candidate = response.Candidates?.FirstOrDefault();
        var text = new StringBuilder();
        string? textSignature = null;
        var calls = new List<NiroToolCall>();

        foreach (var part in candidate?.Content?.Parts ?? [])
        {
            if (part.FunctionCall is { } call)
            {
                calls.Add(ToToolCall(call, part.ThoughtSignature));
                continue;
            }

            if (part.Thought == true) continue;
            if (!string.IsNullOrEmpty(part.Text)) text.Append(part.Text);
            if (part.ThoughtSignature is { Length: > 0 } signature) textSignature ??= Convert.ToBase64String(signature);
        }

        var (input, cached, output) = Usage(response.UsageMetadata);
        return new ModelTurn
        {
            Text = text.Length == 0 ? null : text.ToString(),
            ToolCalls = calls,
            InputTokens = input,
            CachedInputTokens = cached,
            OutputTokens = output,
            FinishReason = FinishReason(response),
            Metadata = textSignature is null ? null : new Dictionary<string, string> { [ThoughtSignatureKey] = textSignature }
        };
    }

    /// <summary>Input includes cached tokens; output includes thinking tokens (billed as output).</summary>
    public static (int Input, int Cached, int Output) Usage(GenerateContentResponseUsageMetadata? usage) =>
        usage is null
            ? (0, 0, 0)
            : (usage.PromptTokenCount ?? 0, usage.CachedContentTokenCount ?? 0,
                (usage.CandidatesTokenCount ?? 0) + (usage.ThoughtsTokenCount ?? 0));

    public static string? FinishReason(GenerateContentResponse response) =>
        response.Candidates?.FirstOrDefault()?.FinishReason?.Value
        ?? response.PromptFeedback?.BlockReason?.Value;

    public static string ResponseText(GenerateContentResponse response) =>
        string.Concat((response.Candidates?.FirstOrDefault()?.Content?.Parts ?? [])
            .Where(p => p.Thought != true && !string.IsNullOrEmpty(p.Text))
            .Select(p => p.Text));

    private static List<Part> AssistantParts(ChatMessage message, bool includeToolCalls)
    {
        var parts = new List<Part>();
        if (!string.IsNullOrEmpty(message.Content))
            parts.Add(new Part { Text = message.Content, ThoughtSignature = Signature(message.Metadata) });
        if (!includeToolCalls) return parts;

        foreach (var call in message.ToolCalls ?? [])
        {
            parts.Add(new Part
            {
                FunctionCall = new FunctionCall
                {
                    Id = call.Metadata?.GetValueOrDefault(FunctionCallIdKey),
                    Name = call.Name,
                    Args = ParseObject(call.ArgumentsJson)
                },
                ThoughtSignature = Signature(call.Metadata)
            });
        }

        return parts;
    }

    private static Part ToolResultPart(ChatMessage message, HashSet<string> geminiCallIds) => new()
    {
        FunctionResponse = new FunctionResponse
        {
            Id = message.ToolCallId is { } id && geminiCallIds.Contains(id) ? id : null,
            Name = message.ToolName ?? string.Empty,
            Response = ToolResponseObject(message.Content)
        }
    };

    /// <summary>A JSON-object result is sent as-is; anything else is wrapped as <c>{"output": ...}</c>.</summary>
    private static Dictionary<string, object> ToolResponseObject(string? content)
    {
        if (string.IsNullOrWhiteSpace(content)) return new() { [ToolOutputKey] = string.Empty };
        try
        {
            using var doc = JsonDocument.Parse(content);
            if (doc.RootElement.ValueKind == JsonValueKind.Object) return ParseObject(content);
            return new() { [ToolOutputKey] = doc.RootElement.Clone() };
        }
        catch (JsonException)
        {
            return new() { [ToolOutputKey] = content };
        }
    }

    private static NiroToolCall ToToolCall(FunctionCall call, byte[]? signature)
    {
        Dictionary<string, string>? metadata = null;
        if (signature is { Length: > 0 }) (metadata ??= [])[ThoughtSignatureKey] = Convert.ToBase64String(signature);
        if (!string.IsNullOrEmpty(call.Id)) (metadata ??= [])[FunctionCallIdKey] = call.Id;

        var args = call.Args is null ? "{}" : JsonSerializer.Serialize(call.Args, ToolSchemaJson.SerializerOptions);
        return new NiroToolCall(call.Id ?? string.Empty, call.Name ?? string.Empty, args) { Metadata = metadata };
    }

    private static Dictionary<string, object> ParseObject(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json)?
                .ToDictionary(kv => kv.Key, kv => (object)kv.Value) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static byte[]? Signature(Dictionary<string, string>? metadata)
    {
        if (metadata?.GetValueOrDefault(ThoughtSignatureKey) is not { Length: > 0 } value) return null;
        try
        {
            return Convert.FromBase64String(value);
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
