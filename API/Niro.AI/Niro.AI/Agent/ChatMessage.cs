using System.Text.Json.Serialization;

namespace Niro.AI.Agent;

/// <summary>Role of a persisted message. System instructions are never persisted, so there is no System role.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ChatRole>))]
public enum ChatRole
{
    User,
    Assistant,
    Tool
}

/// <summary>
/// Provider-neutral history message. Shapes:
/// <list type="bullet">
/// <item><c>User</c>: <see cref="Content"/>.</item>
/// <item><c>Assistant</c>: <see cref="Content"/> and/or <see cref="ToolCalls"/>.</item>
/// <item><c>Tool</c>: <see cref="ToolCallId"/>, <see cref="ToolName"/>, <see cref="Content"/> (the tool result data).</item>
/// </list>
/// </summary>
public sealed class ChatMessage
{
    public ChatRole Role { get; set; }
    public string? Content { get; set; }

    /// <summary>For <see cref="ChatRole.Tool"/> messages: id of the <see cref="ToolCall"/> being answered.</summary>
    public string? ToolCallId { get; set; }

    /// <summary>For <see cref="ChatRole.Tool"/> messages: name of the tool (Gemini function responses need it).</summary>
    public string? ToolName { get; set; }

    /// <summary>For <see cref="ChatRole.Assistant"/> messages that requested tools.</summary>
    public List<ToolCall>? ToolCalls { get; set; }

    /// <summary>
    /// Opaque provider data that must round-trip (e.g. reasoning signatures). Keys are prefixed with the
    /// provider id (<c>"gemini:..."</c>); other providers ignore keys they don't own.
    /// </summary>
    public Dictionary<string, string>? Metadata { get; set; }

    [JsonIgnore]
    public bool HasToolCalls => ToolCalls is { Count: > 0 };

    public static ChatMessage User(string content) => new() { Role = ChatRole.User, Content = content };

    public static ChatMessage Assistant(string content) => new() { Role = ChatRole.Assistant, Content = content };

    public static ChatMessage AssistantToolCalls(IEnumerable<ToolCall> toolCalls, string? content = null) =>
        new() { Role = ChatRole.Assistant, Content = string.IsNullOrEmpty(content) ? null : content, ToolCalls = toolCalls.ToList() };

    public static ChatMessage ToolResult(string toolCallId, string toolName, string content) =>
        new() { Role = ChatRole.Tool, ToolCallId = toolCallId, ToolName = toolName, Content = content };
}

/// <summary>
/// A tool call requested by the model. <paramref name="ArgumentsJson"/> is a JSON object string (<c>"{}"</c> when empty).
/// </summary>
/// <remarks>
/// Providers without call ids (e.g. some Gemini responses) may return an empty <see cref="Id"/>;
/// <see cref="AgentOrchestratorBase"/> assigns a unique one before storing it.
/// </remarks>
public sealed record ToolCall(string Id, string Name, string ArgumentsJson)
{
    /// <summary>Opaque provider data that must round-trip, e.g. <c>"gemini:thoughtSignature"</c>. Keys are provider-prefixed.</summary>
    public Dictionary<string, string>? Metadata { get; init; }
}
