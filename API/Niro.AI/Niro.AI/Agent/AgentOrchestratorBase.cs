using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Niro.AI.Tools;

namespace Niro.AI.Agent;

/// <summary>
/// Implements the tool-calling loop once for every provider. A provider only maps the neutral history and tools
/// to its SDK in <see cref="CallModelAsync"/> and maps the response back to a <see cref="ModelTurn"/>.
/// </summary>
/// <remarks>
/// Loop rules: bounded by <see cref="AgentRunOptions.MaxIterations"/>; tool exceptions become a failed
/// <see cref="ToolResponse"/> fed back to the model; the assistant tool-call message is stored before its tool results;
/// token usage is summed across iterations; instructions are passed on every call and never stored.
/// </remarks>
public abstract class AgentOrchestratorBase(ILogger logger) : IAgentOrchestrator
{
    protected ILogger Logger { get; } = logger;

    public abstract string ProviderId { get; }

    public virtual IConversationContext CreateConversationContext(string? history) => ConversationContext.Load(history);

    public async Task<IExecutionResult> ExecuteAsync(
        IConversationContext context,
        IToolProvider? toolProvider,
        string instructions,
        string prompt,
        AgentRunOptions? options = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context is not ConversationContext conversation)
            throw new ArgumentException(
                $"Expected a {nameof(ConversationContext)} created by {nameof(CreateConversationContext)}.", nameof(context));

        var runOptions = ResolveOptions(options ?? new AgentRunOptions());
        var tools = toolProvider is null
            ? ToolSet.Empty
            : await ToolSchemaCache.GetOrCreateAsync(toolProvider, ct).ConfigureAwait(false);

        conversation.AddUser(prompt);
        if (runOptions.MaxHistoryMessages is { } max) conversation.TrimTo(max);

        var result = new ExecutionResult { ProviderId = ProviderId };
        var maxIterations = Math.Max(1, runOptions.MaxIterations);

        for (var iteration = 1; iteration <= maxIterations; iteration++)
        {
            ct.ThrowIfCancellationRequested();
            result.Iterations = iteration;

            var sw = Stopwatch.StartNew();
            var turn = await CallModelAsync(conversation.Messages, instructions ?? string.Empty, tools, runOptions, ct)
                .ConfigureAwait(false);
            sw.Stop();
            result.AddUsage(turn);

            Logger.LogInformation(
                "Niro.AI {Provider} iteration {Iteration}: {ToolCallCount} tool call(s), finish {FinishReason}, " +
                "tokens in {InputTokens} (cached {CachedTokens}) out {OutputTokens}, {ElapsedMs} ms",
                ProviderId, iteration, turn.ToolCalls.Count, turn.FinishReason,
                turn.InputTokens, turn.CachedInputTokens, turn.OutputTokens, sw.ElapsedMilliseconds);

            if (!turn.HasToolCalls)
            {
                result.Result = turn.Text ?? string.Empty;
                conversation.Add(new ChatMessage { Role = ChatRole.Assistant, Content = result.Result, Metadata = turn.Metadata });
                return result;
            }

            var calls = turn.ToolCalls.Select(NormalizeCall).ToList();
            var assistant = ChatMessage.AssistantToolCalls(calls, turn.Text);
            assistant.Metadata = turn.Metadata;
            conversation.Add(assistant);

            foreach (var call in calls)
            {
                var response = await ExecuteToolAsync(toolProvider, call, ct).ConfigureAwait(false);
                conversation.AddToolResult(call, response.Data ?? string.Empty);
                result.ToolCalls.Add(call.Name);
            }
        }

        Logger.LogWarning("Niro.AI {Provider} reached max iterations ({MaxIterations})", ProviderId, maxIterations);
        result.MaxIterationsReached = true;
        result.Result = runOptions.FallbackResult;
        conversation.AddAssistant(result.Result);
        return result;
    }

    /// <summary>
    /// Performs one model call. <paramref name="history"/> is the full neutral history (the new user prompt is its last
    /// user message, followed by any tool round-trips of this turn); do not mutate it.
    /// Map <paramref name="instructions"/> to the SDK's system prompt and <paramref name="tools"/> to SDK tools
    /// (use <see cref="GetProviderTools{T}"/> to cache the conversion). Return all requested tool calls, or none for a final answer.
    /// </summary>
    protected abstract Task<ModelTurn> CallModelAsync(
        IReadOnlyList<ChatMessage> history,
        string instructions,
        ToolSet tools,
        AgentRunOptions options,
        CancellationToken ct);

    /// <summary>Applies provider defaults to the caller's options. Typically <c>options.WithDefaults(_providerOptions)</c>.</summary>
    protected virtual AgentRunOptions ResolveOptions(AgentRunOptions options) => options;

    /// <summary>Converts core tools to SDK tools once per <c>ProviderId:tools.Name</c>.</summary>
    protected IReadOnlyList<T> GetProviderTools<T>(ToolSet tools, Func<Tool, T> convert) =>
        ToolSchemaCache.GetOrAdd(ProviderId, tools, convert);

    private static ToolCall NormalizeCall(ToolCall call) => call with
    {
        Id = string.IsNullOrWhiteSpace(call.Id) ? $"call_{Guid.NewGuid():N}" : call.Id,
        ArgumentsJson = string.IsNullOrWhiteSpace(call.ArgumentsJson) ? "{}" : call.ArgumentsJson
    };

    private async Task<ToolResponse> ExecuteToolAsync(IToolProvider? toolProvider, ToolCall call, CancellationToken ct)
    {
        if (toolProvider is null)
            return new ToolResponse(false, $"Tool '{call.Name}' is not available.");

        var sw = Stopwatch.StartNew();
        ToolResponse response;
        try
        {
            response = await toolProvider.ExecuteToolAsync(new ToolRequest(call.Name, call.ArgumentsJson), ct).ConfigureAwait(false)
                       ?? new ToolResponse(false, "Tool returned no response.");
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Niro.AI tool {Tool} failed", call.Name);
            response = new ToolResponse(false, $"Error: {ex.Message}");
        }

        Logger.LogInformation("Niro.AI tool {Tool} success {Success} in {ElapsedMs} ms",
            call.Name, response.Success, sw.ElapsedMilliseconds);
        return response;
    }
}
