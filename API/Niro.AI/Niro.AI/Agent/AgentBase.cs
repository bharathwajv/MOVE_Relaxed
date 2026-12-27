using Niro.AI.Tools;

namespace Niro.AI.Agent;

/// <summary>
/// Thin <see cref="IAgent"/> helper: load history → run the orchestrator → save history.
/// Loading prompt files is the host's job; override <see cref="GetInstructionsAsync"/>.
/// </summary>
public abstract class AgentBase(
    IAgentOrchestrator orchestrator,
    IToolProvider? toolProvider,
    ISessionHistoryStore historyStore) : IAgent
{
    protected IAgentOrchestrator Orchestrator { get; } = orchestrator;
    protected IToolProvider? ToolProvider { get; } = toolProvider;
    protected ISessionHistoryStore HistoryStore { get; } = historyStore;

    /// <summary>Session key used with <see cref="ISessionHistoryStore"/>.</summary>
    protected abstract string SessionId { get; }

    protected abstract Task<string> GetInstructionsAsync(CancellationToken ct);

    protected virtual AgentRunOptions? GetOptions() => null;

    public virtual async Task<IExecutionResult> ChatAsync(string prompt, CancellationToken ct = default)
    {
        var instructions = await GetInstructionsAsync(ct).ConfigureAwait(false);
        var history = await HistoryStore.LoadAsync(SessionId, ct).ConfigureAwait(false);
        var context = Orchestrator.CreateConversationContext(history);

        var result = await Orchestrator.ExecuteAsync(context, ToolProvider, instructions, prompt, GetOptions(), ct)
            .ConfigureAwait(false);

        await HistoryStore.SaveAsync(SessionId, context.Save(), ct).ConfigureAwait(false);
        return result;
    }
}
