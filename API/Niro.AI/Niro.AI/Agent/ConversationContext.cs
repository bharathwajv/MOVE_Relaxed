using System.Text.Json;
using System.Text.Json.Serialization;

namespace Niro.AI.Agent;

/// <summary>
/// Provider-neutral conversation history shared by all orchestrators, so a session can switch provider mid-way
/// and the host stores a single JSON shape: <c>{"version":1,"messages":[...]}</c>.
/// </summary>
public sealed class ConversationContext : IConversationContext
{
    public const int CurrentVersion = 1;

    public static JsonSerializerOptions JsonOptions { get; } = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly List<ChatMessage> _messages;

    public ConversationContext() : this([]) { }

    public ConversationContext(IEnumerable<ChatMessage> messages) => _messages = messages.ToList();

    public IReadOnlyList<ChatMessage> Messages => _messages;

    /// <summary>Loads history produced by <see cref="Save"/>. Also accepts a bare message array. Null/blank gives an empty history.</summary>
    /// <exception cref="JsonException">The string is not valid conversation JSON.</exception>
    public static ConversationContext Load(string? history)
    {
        if (string.IsNullOrWhiteSpace(history)) return new ConversationContext();

        var trimmed = history.AsSpan().TrimStart();
        if (trimmed.Length > 0 && trimmed[0] == '[')
            return new ConversationContext(JsonSerializer.Deserialize<List<ChatMessage>>(history, JsonOptions) ?? []);

        var envelope = JsonSerializer.Deserialize<Envelope>(history, JsonOptions);
        return new ConversationContext(envelope?.Messages ?? []);
    }

    public string Save() => JsonSerializer.Serialize(new Envelope(CurrentVersion, _messages), JsonOptions);

    public void Add(ChatMessage message) => _messages.Add(message);

    public void AddUser(string content) => _messages.Add(ChatMessage.User(content));

    public void AddAssistant(string content) => _messages.Add(ChatMessage.Assistant(content));

    public void AddAssistantToolCalls(IEnumerable<ToolCall> toolCalls, string? content = null) =>
        _messages.Add(ChatMessage.AssistantToolCalls(toolCalls, content));

    public void AddToolResult(ToolCall call, string content) =>
        _messages.Add(ChatMessage.ToolResult(call.Id, call.Name, content));

    public void Clear() => _messages.Clear();

    /// <summary>
    /// Keeps at most the last <paramref name="maxMessages"/> messages. The kept history always starts at a
    /// <see cref="ChatRole.User"/> message, so an assistant tool-call message is never separated from its tool results
    /// (and providers that require a leading user turn are satisfied). This may keep fewer than <paramref name="maxMessages"/>.
    /// </summary>
    public void TrimTo(int maxMessages)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxMessages);
        if (_messages.Count <= maxMessages) return;

        var start = _messages.Count - maxMessages;
        while (start < _messages.Count && _messages[start].Role != ChatRole.User) start++;
        _messages.RemoveRange(0, start);
    }

    private sealed record Envelope(int Version, List<ChatMessage> Messages);
}
