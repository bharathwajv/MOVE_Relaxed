using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Niro.AI.Agent;
using Niro.AI.Tools;

namespace Niro.AI.Tests.Integration;

/// <summary>
/// Live end-to-end runs of each provider's orchestrator with a single tool. Skipped unless the provider's
/// API-key environment variable is set (see <see cref="ProviderTestHost"/>).
/// </summary>
[Trait("Category", "Integration")]
public class LiveOrchestratorTests
{
    private const string FixedTime = "2031-07-04T09:15:00Z";

    private sealed class TimeTools : IToolProvider
    {
        public string Name => "live-integration-time-tools";

        [Tool("GetTime", "Returns the current UTC time as an ISO-8601 string.")]
        public string GetTime() => FixedTime;

        public Task<List<Tool>> GetTools(CancellationToken ct = default) => Task.FromResult(this.CreateTools());
        public Task<ToolResponse> ExecuteToolAsync(ToolRequest toolRequest, CancellationToken ct = default) => this.InvokeToolAsync(toolRequest, ct);
    }

    [EnvironmentFact(ProviderTestHost.OpenAIKeyVariable)]
    public Task OpenAI_RunsGetTimeTool() =>
        RunAsync(ProviderIds.OpenAI, "OpenAI", ProviderTestHost.OpenAIKeyVariable, (s, c) => s.AddOpenAIAI(c));

    [EnvironmentFact(ProviderTestHost.GeminiKeyVariable)]
    public Task Gemini_RunsGetTimeTool() =>
        RunAsync(ProviderIds.Gemini, "Gemini", ProviderTestHost.GeminiKeyVariable, (s, c) => s.AddGeminiAI(c));

    [EnvironmentFact(ProviderTestHost.AnthropicKeyVariable)]
    public Task Anthropic_RunsGetTimeTool() =>
        RunAsync(ProviderIds.Anthropic, "Anthropic", ProviderTestHost.AnthropicKeyVariable, (s, c) => s.AddAnthropicAI(c));

    [EnvironmentFact(ProviderTestHost.DeepSeekKeyVariable)]
    public Task DeepSeek_RunsGetTimeTool() =>
        RunAsync(ProviderIds.DeepSeek, "DeepSeek", ProviderTestHost.DeepSeekKeyVariable, (s, c) => s.AddDeepSeekAI(c));

    private static async Task RunAsync(string providerId, string section, string keyVariable,
        Func<IServiceCollection, IConfiguration, IServiceCollection> register)
    {
        using var sp = ProviderTestHost.Build(register,
            ProviderTestHost.ApiKeyConfig(section, Environment.GetEnvironmentVariable(keyVariable)!));
        var orchestrator = sp.GetRequiredService<IAgentOrchestratorFactory>().Get(providerId);
        var context = orchestrator.CreateConversationContext(null);
        using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(2));

        var result = await orchestrator.ExecuteAsync(context, new TimeTools(),
            "You are a test assistant. Always call the GetTime tool to learn the time, then reply with the exact value it returned.",
            "What time is it right now?", ct: cts.Token);

        Assert.Equal(providerId, result.ProviderId);
        Assert.Contains("GetTime", result.ToolCalls);
        Assert.False(result.MaxIterationsReached);
        Assert.True(result.InputTokenCount > 0);
        Assert.True(result.OutputTokenCount > 0);
        Assert.Contains("9:15", result.Result);

        var reloaded = orchestrator.CreateConversationContext(context.Save());
        Assert.False(string.IsNullOrWhiteSpace(reloaded.Save()));
    }
}
