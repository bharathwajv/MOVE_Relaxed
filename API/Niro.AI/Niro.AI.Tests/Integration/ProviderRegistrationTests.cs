using Microsoft.Extensions.DependencyInjection;
using Niro.AI.Agent;
using Niro.AI.Anthropic;
using Niro.AI.Chat;
using Niro.AI.Classifications;
using Niro.AI.DeepSeek;
using Niro.AI.DependencyInjection;
using Niro.AI.Jev;
using Niro.AI.Embeddings;
using Niro.AI.Gemini;
using Niro.AI.Generation;
using Niro.AI.OpenAI;

namespace Niro.AI.Tests.Integration;

/// <summary>Offline: each <c>Add*AI</c> registers and resolves its keyed services with a dummy API key.</summary>
public class ProviderRegistrationTests
{
    private static void AssertRegistered(ServiceProvider sp, string providerId, params Type[] serviceTypes)
    {
        var registered = sp.GetServices<NiroProviderRegistration>()
            .Where(r => r.ProviderId == providerId)
            .Select(r => r.ServiceType)
            .ToHashSet();
        Assert.Equal(serviceTypes.ToHashSet(), registered);
    }

    [Fact]
    public void AddOpenAIAI_RegistersAndResolvesKeyedServices()
    {
        using var sp = ProviderTestHost.Build((s, c) => s.AddOpenAIAI(c),
            ProviderTestHost.ApiKeyConfig("OpenAI", "sk-test"));

        AssertRegistered(sp, ProviderIds.OpenAI,
            typeof(IAgentOrchestrator), typeof(IChatCompletion), typeof(IEmbedding), typeof(IGenerationProvider));
        Assert.IsType<OpenAIAgentOrchestrator>(sp.GetRequiredKeyedService<IAgentOrchestrator>(ProviderIds.OpenAI));
        Assert.IsType<OpenAIChatCompletion>(sp.GetRequiredKeyedService<IChatCompletion>(ProviderIds.OpenAI));
        Assert.IsType<OpenAIEmbedding>(sp.GetRequiredKeyedService<IEmbedding>(ProviderIds.OpenAI));
        Assert.IsType<OpenAIGenerationProvider>(sp.GetRequiredKeyedService<IGenerationProvider>(ProviderIds.OpenAI));
        Assert.Equal(ProviderIds.OpenAI, sp.GetRequiredService<IAgentOrchestratorFactory>().Get().ProviderId);
        Assert.IsType<OpenAIGenerationProvider>(sp.GetRequiredService<IGenerationProviderRegistry>().GetRequired(ProviderIds.OpenAI));
    }

    [Fact]
    public void AddGeminiAI_RegistersAndResolvesKeyedServices()
    {
        using var sp = ProviderTestHost.Build((s, c) => s.AddGeminiAI(c),
            ProviderTestHost.ApiKeyConfig("Gemini", "test-key"));

        AssertRegistered(sp, ProviderIds.Gemini,
            typeof(IAgentOrchestrator), typeof(IChatCompletion), typeof(IEmbedding), typeof(IGenerationProvider));
        Assert.IsType<GeminiAgentOrchestrator>(sp.GetRequiredKeyedService<IAgentOrchestrator>(ProviderIds.Gemini));
        Assert.IsType<GeminiChatCompletion>(sp.GetRequiredKeyedService<IChatCompletion>(ProviderIds.Gemini));
        Assert.IsType<GeminiEmbedding>(sp.GetRequiredKeyedService<IEmbedding>(ProviderIds.Gemini));
        Assert.IsType<GeminiGenerationProvider>(sp.GetRequiredKeyedService<IGenerationProvider>(ProviderIds.Gemini));
        Assert.Equal(ProviderIds.Gemini, sp.GetRequiredService<IAgentOrchestratorFactory>().Get().ProviderId);
    }

    [Fact]
    public void AddAnthropicAI_RegistersChatServicesOnly()
    {
        using var sp = ProviderTestHost.Build((s, c) => s.AddAnthropicAI(c),
            ProviderTestHost.ApiKeyConfig("Anthropic", "sk-ant-test"));

        AssertRegistered(sp, ProviderIds.Anthropic, typeof(IAgentOrchestrator), typeof(IChatCompletion));
        Assert.IsType<AnthropicAgentOrchestrator>(sp.GetRequiredKeyedService<IAgentOrchestrator>(ProviderIds.Anthropic));
        Assert.IsType<AnthropicChatCompletion>(sp.GetRequiredKeyedService<IChatCompletion>(ProviderIds.Anthropic));
        Assert.Null(sp.GetKeyedService<IEmbedding>(ProviderIds.Anthropic));
        Assert.Empty(sp.GetRequiredService<IGenerationProviderRegistry>().Providers);
    }

    [Fact]
    public void AddDeepSeekAI_RegistersChatServicesOnly()
    {
        using var sp = ProviderTestHost.Build((s, c) => s.AddDeepSeekAI(c),
            ProviderTestHost.ApiKeyConfig("DeepSeek", "sk-test"));

        AssertRegistered(sp, ProviderIds.DeepSeek, typeof(IAgentOrchestrator), typeof(IChatCompletion));
        Assert.IsType<DeepSeekAgentOrchestrator>(sp.GetRequiredKeyedService<IAgentOrchestrator>(ProviderIds.DeepSeek));
        var chat = sp.GetRequiredKeyedService<IChatCompletion>(ProviderIds.DeepSeek);
        Assert.IsType<DeepSeekChatCompletion>(chat);
        Assert.IsAssignableFrom<IStreamingChatCompletion>(chat);
        Assert.Null(sp.GetKeyedService<IEmbedding>(ProviderIds.DeepSeek));
        Assert.Empty(sp.GetRequiredService<IGenerationProviderRegistry>().Providers);
        Assert.Equal(ProviderIds.DeepSeek, sp.GetRequiredService<IAgentOrchestratorFactory>().Get().ProviderId);
    }

    [Fact]
    public void AddJevAI_RegistersClassificationOnly()
    {
        using var sp = ProviderTestHost.Build((s, c) => s.AddJevAI(c),
            ProviderTestHost.ApiKeyConfig("Jev", "ts_test"));

        AssertRegistered(sp, ProviderIds.Jev, typeof(IClassification));
        Assert.IsType<JevClassification>(sp.GetRequiredKeyedService<IClassification>(ProviderIds.Jev));
        Assert.Null(sp.GetKeyedService<IAgentOrchestrator>(ProviderIds.Jev));
        Assert.Null(sp.GetKeyedService<IChatCompletion>(ProviderIds.Jev));
        Assert.Empty(sp.GetRequiredService<IGenerationProviderRegistry>().Providers);
    }

    [Fact]
    public void AllProviders_CoexistAndUseConfiguredDefault()
    {
        using var sp = ProviderTestHost.Build((s, c) => s.AddOpenAIAI(c).AddGeminiAI(c).AddAnthropicAI(c).AddDeepSeekAI(c),
            new()
            {
                ["AI:DefaultChatProvider"] = ProviderIds.Anthropic,
                ["AI:OpenAI:ApiKey"] = "sk-test",
                ["AI:Gemini:ApiKey"] = "test-key",
                ["AI:Anthropic:ApiKey"] = "sk-ant-test",
                ["AI:DeepSeek:ApiKey"] = "sk-test"
            });

        var factory = sp.GetRequiredService<IAgentOrchestratorFactory>();

        Assert.Equal([ProviderIds.OpenAI, ProviderIds.Gemini, ProviderIds.Anthropic, ProviderIds.DeepSeek], factory.AvailableProviders);
        Assert.IsType<AnthropicAgentOrchestrator>(factory.Get());
        Assert.Equal(2, sp.GetRequiredService<IGenerationProviderRegistry>().Providers.Count);
    }

    [Fact]
    public void MissingApiKey_ThrowsOnResolveWithSectionName()
    {
        using var sp = ProviderTestHost.Build((s, c) => s.AddOpenAIAI(c), []);

        var ex = Assert.ThrowsAny<Exception>(() => sp.GetRequiredKeyedService<IAgentOrchestrator>(ProviderIds.OpenAI));
        Assert.Contains("AI:OpenAI:ApiKey", ex.Message);
    }
}
