using Microsoft.Extensions.Logging.Abstractions;
using Niro.AI.Agent;
using Niro.AI.Tools;

namespace Niro.AI.Tests.Agent;

/// <summary>Returns queued <see cref="ModelTurn"/>s and records what each model call received.</summary>
internal sealed class ScriptedOrchestrator(params ModelTurn[] turns) : AgentOrchestratorBase(NullLogger.Instance)
{
    private readonly Queue<ModelTurn> _turns = new(turns);

    public sealed record Call(IReadOnlyList<ChatMessage> History, string Instructions, ToolSet Tools, AgentRunOptions Options);

    public List<Call> Calls { get; } = [];

    public override string ProviderId => "fake";

    protected override Task<ModelTurn> CallModelAsync(
        IReadOnlyList<ChatMessage> history, string instructions, ToolSet tools, AgentRunOptions options, CancellationToken ct)
    {
        Calls.Add(new Call(history.ToList(), instructions, tools, options));
        if (_turns.Count == 0) throw new InvalidOperationException("No scripted turns left.");
        return Task.FromResult(_turns.Dequeue());
    }
}
