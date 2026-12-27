using Anthropic;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Niro.AI.Agent;
using Niro.AI.Tools;

namespace Niro.AI.Anthropic;

/// <summary>
/// Tool-calling agent on the Claude Messages API (tryAGI SDK). Instructions map to <c>system</c>, tools to custom tools
/// with <c>tool_choice: auto</c>. Reads the <c>disableParallelToolUse</c> key of <see cref="AgentRunOptions.Extra"/>.
/// </summary>
public sealed class AnthropicAgentOrchestrator(
    IOptions<AnthropicProviderOptions> options,
    [FromKeyedServices(ProviderIds.Anthropic)] AnthropicClient client,
    ILogger<AnthropicAgentOrchestrator> logger) : AgentOrchestratorBase(logger)
{
    private readonly AnthropicProviderOptions _options = options.Value;

    public override string ProviderId => ProviderIds.Anthropic;

    protected override AgentRunOptions ResolveOptions(AgentRunOptions options) => options.WithDefaults(_options);

    protected override async Task<ModelTurn> CallModelAsync(
        IReadOnlyList<ChatMessage> history,
        string instructions,
        ToolSet tools,
        AgentRunOptions options,
        CancellationToken ct)
    {
        var request = new CreateMessageParams
        {
            Model = options.Model ?? AnthropicProviderOptions.DefaultChatModel,
            MaxTokens = options.MaxOutputTokens ?? AnthropicProviderOptions.DefaultMaxOutputTokens,
            Messages = AnthropicMapping.ToMessages(history)
        };
        AnthropicMapping.SetTemperature(request, options.Temperature);
        if (!string.IsNullOrWhiteSpace(instructions)) request.System = instructions;

        var providerTools = GetProviderTools(tools, AnthropicMapping.ToTool);
        if (providerTools.Count > 0)
        {
            request.Tools = [.. providerTools];
            request.ToolChoice = new ToolChoiceAuto
            {
                DisableParallelToolUse = AnthropicMapping.IsTrue(options.Extra, AnthropicMapping.DisableParallelToolUseKey) ? true : null
            };
        }

        var message = await client.MessagesPostAsync(request, cancellationToken: ct).ConfigureAwait(false);

        var (input, cached, output) = AnthropicMapping.GetUsage(message);
        return new ModelTurn
        {
            Text = AnthropicMapping.GetText(message),
            ToolCalls = AnthropicMapping.ToToolCalls(message),
            InputTokens = input,
            CachedInputTokens = cached,
            OutputTokens = output,
            FinishReason = AnthropicMapping.ToFinishReason(message.StopReason)
        };
    }
}
