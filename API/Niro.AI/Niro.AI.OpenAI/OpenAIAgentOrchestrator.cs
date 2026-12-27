using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Niro.AI.Agent;
using Niro.AI.Tools;
using OpenAI;
using OpenAI.Chat;
using NiroChatMessage = Niro.AI.Agent.ChatMessage;

namespace Niro.AI.OpenAI;

/// <summary>
/// Tool-calling agent on OpenAI Chat Completions. Reads the <c>reasoningEffort</c>, <c>parallelToolCalls</c> and
/// <c>endUserId</c> keys of <see cref="AgentRunOptions.Extra"/>.
/// </summary>
public sealed class OpenAIAgentOrchestrator(
    IOptions<OpenAIProviderOptions> options,
    [FromKeyedServices(ProviderIds.OpenAI)] OpenAIClient client,
    ILogger<OpenAIAgentOrchestrator> logger) : AgentOrchestratorBase(logger)
{
    private readonly OpenAIProviderOptions _options = options.Value;
    private readonly ConcurrentDictionary<string, ChatClient> _chatClients = new(StringComparer.Ordinal);

    public override string ProviderId => ProviderIds.OpenAI;

    protected override AgentRunOptions ResolveOptions(AgentRunOptions options) => options.WithDefaults(_options);

    protected override async Task<ModelTurn> CallModelAsync(
        IReadOnlyList<NiroChatMessage> history,
        string instructions,
        ToolSet tools,
        AgentRunOptions options,
        CancellationToken ct)
    {
        var model = options.Model ?? OpenAIProviderOptions.DefaultChatModel;
        var chat = _chatClients.GetOrAdd(model, client.GetChatClient);

        var request = new ChatCompletionOptions
        {
            Temperature = options.Temperature,
            MaxOutputTokenCount = options.MaxOutputTokens
        };
        foreach (var tool in GetProviderTools(tools, OpenAIChatMapping.ToChatTool)) request.Tools.Add(tool);
        OpenAIChatMapping.ApplyExtras(request, options.Extra, request.Tools.Count > 0);

        var messages = OpenAIChatMapping.ToMessages(history, instructions);
        ChatCompletion completion = await chat.CompleteChatAsync(messages, request, ct).ConfigureAwait(false);

        var (input, cached, output) = OpenAIChatMapping.GetUsage(completion);
        return new ModelTurn
        {
            Text = OpenAIChatMapping.GetText(completion),
            ToolCalls = OpenAIChatMapping.ToToolCalls(completion),
            InputTokens = input,
            CachedInputTokens = cached,
            OutputTokens = output,
            FinishReason = OpenAIChatMapping.ToFinishReason(completion.FinishReason)
        };
    }
}
