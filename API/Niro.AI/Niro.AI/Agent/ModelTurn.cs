namespace Niro.AI.Agent;

/// <summary>
/// The result of one model call, returned by <see cref="AgentOrchestratorBase.CallModelAsync"/>.
/// </summary>
/// <remarks>
/// Token convention: <see cref="InputTokens"/> is all input tokens including cached ones, and
/// <see cref="CachedInputTokens"/> is the cached subset (for Anthropic, add cache read/creation tokens to InputTokens).
/// </remarks>
public sealed record ModelTurn
{
    /// <summary>Assistant text. May accompany tool calls.</summary>
    public string? Text { get; init; }

    /// <summary>Tool calls requested by the model; empty means this is the final answer.</summary>
    public IReadOnlyList<ToolCall> ToolCalls { get; init; } = [];

    public int InputTokens { get; init; }
    public int CachedInputTokens { get; init; }
    public int OutputTokens { get; init; }

    /// <summary>Provider finish/stop reason, for logging only.</summary>
    public string? FinishReason { get; init; }

    /// <summary>Opaque provider data to store on the assistant message (keys provider-prefixed).</summary>
    public Dictionary<string, string>? Metadata { get; init; }

    public bool HasToolCalls => ToolCalls.Count > 0;
}
