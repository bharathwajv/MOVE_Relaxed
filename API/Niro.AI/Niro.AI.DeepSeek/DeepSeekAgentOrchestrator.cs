using DeepSeek.Core;
using DeepSeek.Core.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Niro.AI.Agent;
using Niro.AI.Tools;

namespace Niro.AI.DeepSeek;

/// <summary>
/// Tool-calling agent on DeepSeek Chat Completions (<c>Ater.DeepSeek.Core</c>). Reads the <c>thinking</c> and
/// <c>reasoningEffort</c> keys of <see cref="AgentRunOptions.Extra"/>. Assistant <c>reasoning_content</c> is stored on
/// the message and sent back with later tool-call turns.
/// </summary>
public sealed class DeepSeekAgentOrchestrator(
    IOptions<DeepSeekProviderOptions> options,
    [FromKeyedServices(ProviderIds.DeepSeek)] DeepSeekClient client,
    ILogger<DeepSeekAgentOrchestrator> logger) : AgentOrchestratorBase(logger)
{
    private readonly DeepSeekProviderOptions _options = options.Value;

    public override string ProviderId => ProviderIds.DeepSeek;

    protected override AgentRunOptions ResolveOptions(AgentRunOptions options) => options.WithDefaults(_options);

    protected override async Task<ModelTurn> CallModelAsync(
        IReadOnlyList<ChatMessage> history,
        string instructions,
        ToolSet tools,
        AgentRunOptions options,
        CancellationToken ct)
    {
        var request = new ChatRequest
        {
            Model = options.Model ?? DeepSeekProviderOptions.DefaultChatModel,
            MaxTokens = options.MaxOutputTokens ?? DeepSeekProviderOptions.DefaultMaxOutputTokens,
            Messages = DeepSeekMapping.ToMessages(history, instructions)
        };
        DeepSeekMapping.SetTemperature(request, options.Temperature);
        DeepSeekMapping.ApplyExtras(request, options.Extra);

        var providerTools = GetProviderTools(tools, DeepSeekMapping.ToTool);
        if (providerTools.Count > 0) request.Tools = [.. providerTools];

        var response = DeepSeekMapping.RequireResponse(client, await client.ChatAsync(request, ct).ConfigureAwait(false));
        var message = response.Choices.FirstOrDefault()?.Message;
        var (input, cached, output) = DeepSeekMapping.GetUsage(response);
        return new ModelTurn
        {
            Text = DeepSeekMapping.GetText(message),
            ToolCalls = DeepSeekMapping.ToToolCalls(message),
            InputTokens = input,
            CachedInputTokens = cached,
            OutputTokens = output,
            FinishReason = response.Choices.FirstOrDefault()?.FinishReason,
            Metadata = DeepSeekMapping.ToMetadata(message)
        };
    }
}
