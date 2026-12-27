using Google.GenAI;
using Google.GenAI.Types;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Niro.AI.Agent;
using Niro.AI.Tools;
using Tool = Google.GenAI.Types.Tool;

namespace Niro.AI.Gemini;

/// <summary>
/// Gemini agent orchestrator (<c>Models.GenerateContentAsync</c>). Tool calls map to <c>FunctionCall</c> parts and results
/// to <c>FunctionResponse</c> parts; thought signatures round-trip via <c>"gemini:thoughtSignature"</c> metadata.
/// Reads <see cref="AgentRunOptions.Extra"/> keys <c>thinkingBudget</c> and <c>thinkingLevel</c>.
/// </summary>
public sealed class GeminiAgentOrchestrator(
    [FromKeyedServices(ProviderIds.Gemini)] Client client,
    IOptions<GeminiProviderOptions> options,
    ILogger<GeminiAgentOrchestrator> logger) : AgentOrchestratorBase(logger)
{
    private readonly GeminiProviderOptions _options = options.Value;

    public override string ProviderId => ProviderIds.Gemini;

    protected override AgentRunOptions ResolveOptions(AgentRunOptions options) => options.WithDefaults(_options);

    protected override async Task<ModelTurn> CallModelAsync(
        IReadOnlyList<ChatMessage> history,
        string instructions,
        ToolSet tools,
        AgentRunOptions options,
        CancellationToken ct)
    {
        var model = options.Model ?? throw new InvalidOperationException("No Gemini chat model configured.");
        var config = new GenerateContentConfig
        {
            SystemInstruction = GeminiMapper.SystemInstruction(instructions),
            Temperature = options.Temperature,
            MaxOutputTokens = options.MaxOutputTokens,
            ThinkingConfig = GeminiMapper.ThinkingConfig(options.Extra)
        };
        if (!tools.IsEmpty)
            config.Tools = [new Tool { FunctionDeclarations = GetProviderTools(tools, GeminiMapper.ToFunctionDeclaration).ToList() }];

        var response = await client.Models
            .GenerateContentAsync(model, GeminiMapper.ToContents(history), config, ct)
            .ConfigureAwait(false);
        return GeminiMapper.ToModelTurn(response);
    }
}
