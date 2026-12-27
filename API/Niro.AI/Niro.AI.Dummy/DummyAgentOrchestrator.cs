using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Niro.AI.Agent;
using Niro.AI.Tools;

namespace Niro.AI.Dummy;

/// <summary>
/// Stand-in agent. When tools are available it calls one of them (the tool whose name appears in the prompt,
/// otherwise the first tool), then answers with the tool result. The loop itself is <see cref="AgentOrchestratorBase"/>.
/// </summary>
public sealed class DummyAgentOrchestrator(IOptions<DummyProviderOptions> options, ILogger<DummyAgentOrchestrator> logger)
    : AgentOrchestratorBase(logger)
{
    private readonly DummyProviderOptions _options = options.Value;

    public override string ProviderId => ProviderIds.Dummy;

    protected override AgentRunOptions ResolveOptions(AgentRunOptions options) => options.WithDefaults(_options);

    protected override async Task<ModelTurn> CallModelAsync(
        IReadOnlyList<ChatMessage> history,
        string instructions,
        ToolSet tools,
        AgentRunOptions options,
        CancellationToken ct)
    {
        await DummySimulator.DelayAsync(_options.SimulatedDelayMs, ct).ConfigureAwait(false);

        var prompt = history.LastOrDefault(message => message.Role == ChatRole.User)?.Content ?? string.Empty;
        var inputTokens = history.Sum(message => DummySimulator.Estimate(message.Content)) + DummySimulator.Estimate(instructions);
        var mapped = GetProviderTools(tools, tool => tool);

        if (!AlreadyCalledTool(history) && mapped.Count > 0)
        {
            var tool = SelectTool(mapped, prompt);
            var arguments = BuildArguments(tool, prompt);
            return new ModelTurn
            {
                ToolCalls = [new ToolCall(string.Empty, tool.Name, arguments)],
                InputTokens = inputTokens,
                OutputTokens = DummySimulator.Estimate(arguments),
                FinishReason = "tool_calls"
            };
        }

        var notes = history
            .Where(message => message.Role == ChatRole.Tool)
            .Select(message => $"{message.ToolName}: {message.Content}");
        var text = notes.Any()
            ? $"{DummySimulator.ReplyPrefix}{prompt}\nTools: {string.Join(" | ", notes)}"
            : DummySimulator.ReplyPrefix + prompt;

        return new ModelTurn
        {
            Text = text,
            InputTokens = inputTokens,
            OutputTokens = DummySimulator.Estimate(text),
            FinishReason = "stop"
        };
    }

    private static bool AlreadyCalledTool(IReadOnlyList<ChatMessage> history)
    {
        var lastUser = -1;
        for (var i = 0; i < history.Count; i++)
        {
            if (history[i].Role == ChatRole.User)
                lastUser = i;
        }

        return lastUser >= 0 && history.Skip(lastUser + 1).Any(message => message.Role == ChatRole.Tool);
    }

    private static Tool SelectTool(IReadOnlyList<Tool> tools, string prompt)
    {
        foreach (var tool in tools)
        {
            if (prompt.Contains(tool.Name, StringComparison.OrdinalIgnoreCase))
                return tool;
        }

        return tools[0];
    }

    private static string BuildArguments(Tool tool, string prompt)
    {
        if (tool.Parameters.Properties is not { Count: > 0 } properties)
            return "{}";

        var arguments = new JsonObject();
        var usedPrompt = false;
        foreach (var (name, property) in properties)
        {
            arguments[name] = property.Type switch
            {
                "integer" => 1,
                "number" => 0.5,
                "boolean" => true,
                "array" => new JsonArray(),
                "object" => new JsonObject(),
                "string" when property.Enum is { Count: > 0 } names => names[0],
                "string" when !usedPrompt => prompt,
                _ => "simulated"
            };
            if (property.Type == "string")
                usedPrompt = true;
        }

        return arguments.ToJsonString();
    }
}
