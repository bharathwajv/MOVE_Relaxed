using Niro.AI.Tools;

namespace Niro.AI.Agent;

/// <summary>A business-level agent. It owns its instructions, tools and session.</summary>
public interface IAgent
{
    Task<IExecutionResult> ChatAsync(string prompt, CancellationToken ct = default);
}

/// <summary>
/// Provider-specific engine that runs the LLM ⇄ tool loop. Implementations are stateless singletons,
/// registered as keyed services under their <see cref="ProviderId"/> (see <see cref="ProviderIds"/>).
/// </summary>
public interface IAgentOrchestrator
{
    /// <summary>Keyed-service key of this orchestrator, e.g. <see cref="ProviderIds.OpenAI"/>.</summary>
    string ProviderId { get; }

    /// <summary>Loads history saved by <see cref="IConversationContext.Save"/> (from any provider). <c>null</c> gives an empty history.</summary>
    IConversationContext CreateConversationContext(string? history);

    /// <summary>
    /// Adds <paramref name="prompt"/> to <paramref name="context"/>, runs the tool loop and appends the result to the context.
    /// The caller persists the context with <see cref="IConversationContext.Save"/>.
    /// </summary>
    /// <param name="context">A context from <see cref="CreateConversationContext"/>; mutated in place.</param>
    /// <param name="toolProvider">Tools exposed to the model, or <c>null</c> for none.</param>
    /// <param name="instructions">System instructions; prepended on every call and never persisted.</param>
    /// <param name="prompt">The new user message.</param>
    /// <param name="options">Per-call overrides; null values use the provider's configured defaults.</param>
    /// <param name="ct">Cancels the model and tool calls.</param>
    Task<IExecutionResult> ExecuteAsync(
        IConversationContext context,
        IToolProvider? toolProvider,
        string instructions,
        string prompt,
        AgentRunOptions? options = null,
        CancellationToken ct = default);
}

/// <summary>Serializable conversation history. The host stores the string and hands it back next turn.</summary>
public interface IConversationContext
{
    string Save();
}

/// <summary>Final text, tools called and token usage of one agent turn.</summary>
public interface IExecutionResult
{
    string Result { get; }
    List<string> ToolCalls { get; }
    int InputCachedTokenCount { get; }
    int InputTokenCount { get; }
    int OutputTokenCount { get; }
    int TotalTokens { get; }
    string ProviderId { get; }
    int Iterations { get; }
    bool MaxIterationsReached { get; }
}

public sealed class ExecutionResult : IExecutionResult
{
    public string Result { get; set; } = string.Empty;
    public List<string> ToolCalls { get; } = [];

    /// <summary>Subset of <see cref="InputTokenCount"/> served from the provider's prompt cache.</summary>
    public int InputCachedTokenCount { get; set; }

    /// <summary>All input tokens, including cached ones.</summary>
    public int InputTokenCount { get; set; }

    public int OutputTokenCount { get; set; }
    public int TotalTokens => InputTokenCount + OutputTokenCount;
    public string ProviderId { get; set; } = string.Empty;
    public int Iterations { get; set; }
    public bool MaxIterationsReached { get; set; }

    public void AddUsage(ModelTurn turn)
    {
        InputTokenCount += turn.InputTokens;
        InputCachedTokenCount += turn.CachedInputTokens;
        OutputTokenCount += turn.OutputTokens;
    }
}

/// <summary>Stores serialized conversation history per session. Implementations should save atomically per session.</summary>
public interface ISessionHistoryStore
{
    Task<string?> LoadAsync(string sessionId, CancellationToken ct = default);
    Task SaveAsync(string sessionId, string history, CancellationToken ct = default);
}

/// <summary>Resolves a keyed <see cref="IAgentOrchestrator"/>, falling back to <c>AI:DefaultChatProvider</c>.</summary>
public interface IAgentOrchestratorFactory
{
    /// <summary>Provider ids with a registered orchestrator.</summary>
    IReadOnlyList<string> AvailableProviders { get; }

    /// <summary>
    /// Returns the orchestrator for <paramref name="providerId"/>, or the default one when it is null/empty
    /// (<c>AI:DefaultChatProvider</c>, else the only registered orchestrator).
    /// </summary>
    /// <exception cref="InvalidOperationException">No matching orchestrator is registered.</exception>
    IAgentOrchestrator Get(string? providerId = null);

    bool TryGet(string providerId, out IAgentOrchestrator? orchestrator);
}
