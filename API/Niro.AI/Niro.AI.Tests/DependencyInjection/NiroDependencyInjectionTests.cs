using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Niro.AI.Agent;
using Niro.AI.DependencyInjection;
using Niro.AI.Generation;
using Niro.AI.Tools;

namespace Niro.AI.Tests.DependencyInjection;

public class NiroDependencyInjectionTests
{
    private abstract class StubOrchestrator : IAgentOrchestrator
    {
        public abstract string ProviderId { get; }
        public IConversationContext CreateConversationContext(string? history) => ConversationContext.Load(history);

        public Task<IExecutionResult> ExecuteAsync(IConversationContext context, IToolProvider? toolProvider, string instructions,
            string prompt, AgentRunOptions? options = null, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class OpenAIStub : StubOrchestrator
    {
        public override string ProviderId => ProviderIds.OpenAI;
    }

    private sealed class GeminiStub : StubOrchestrator
    {
        public override string ProviderId => ProviderIds.Gemini;
    }

    private sealed class OtherOpenAIStub : StubOrchestrator
    {
        public override string ProviderId => ProviderIds.OpenAI;
    }

    private abstract class StubGenerationProvider : IGenerationProvider
    {
        public abstract ProviderCapabilities Capabilities { get; }
        public Task<GenerationResult> SubmitAsync(GenerationRequest request, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<GenerationResult> CheckStatusAsync(string providerJobId, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class ImageProvider : StubGenerationProvider
    {
        public override ProviderCapabilities Capabilities { get; } = new()
        {
            ProviderId = ProviderIds.OpenAI,
            Modalities = [GenerationModality.Image],
            Operations = new ProviderOperations { TextToImage = true, ImageEdit = true },
            ImageOptions = new ImageOptions { MaskEdit = true },
            CostModel = new CostModel { Unit = CostUnit.PerImage }
        };
    }

    private sealed class VideoProvider : StubGenerationProvider
    {
        public override ProviderCapabilities Capabilities { get; } = new()
        {
            ProviderId = ProviderIds.Gemini,
            Modalities = [GenerationModality.Image, GenerationModality.Video],
            Operations = new ProviderOperations { TextToImage = true, TextToVideo = true },
            CostModel = new CostModel { Unit = CostUnit.PerSecond }
        };
    }

    private static ServiceProvider Build(Action<IServiceCollection, IConfiguration> register, Dictionary<string, string?>? config = null)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(config ?? []).Build();
        var services = new ServiceCollection();
        register(services, configuration);
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    [Fact]
    public void Factory_ResolvesKeyedOrchestratorsById_CaseInsensitively()
    {
        using var sp = Build((s, c) => s
            .AddNiroAI(c)
            .AddNiroAgentOrchestrator<OpenAIStub>(ProviderIds.OpenAI)
            .AddNiroAgentOrchestrator<GeminiStub>(ProviderIds.Gemini));

        var factory = sp.GetRequiredService<IAgentOrchestratorFactory>();

        Assert.Equal([ProviderIds.OpenAI, ProviderIds.Gemini], factory.AvailableProviders);
        Assert.IsType<OpenAIStub>(factory.Get(ProviderIds.OpenAI));
        Assert.IsType<GeminiStub>(factory.Get("GEMINI"));
        Assert.Same(factory.Get(ProviderIds.OpenAI), sp.GetRequiredKeyedService<IAgentOrchestrator>(ProviderIds.OpenAI));
    }

    [Fact]
    public void Factory_DefaultProvider_ComesFromConfiguration()
    {
        using var sp = Build((s, c) => s
                .AddNiroAI(c)
                .AddNiroAgentOrchestrator<OpenAIStub>(ProviderIds.OpenAI)
                .AddNiroAgentOrchestrator<GeminiStub>(ProviderIds.Gemini),
            new() { [NiroAIConfiguration.DefaultChatProviderKey] = ProviderIds.Gemini });

        var factory = sp.GetRequiredService<IAgentOrchestratorFactory>();

        Assert.IsType<GeminiStub>(factory.Get());
        Assert.IsType<GeminiStub>(factory.Get(""));
    }

    [Fact]
    public void Factory_SingleProvider_IsDefaultWithoutConfiguration()
    {
        using var sp = Build((s, c) => s.AddNiroAI(c).AddNiroAgentOrchestrator<OpenAIStub>(ProviderIds.OpenAI));

        Assert.IsType<OpenAIStub>(sp.GetRequiredService<IAgentOrchestratorFactory>().Get());
    }

    [Fact]
    public void Factory_MultipleProvidersWithoutDefault_Throws()
    {
        using var sp = Build((s, c) => s
            .AddNiroAI(c)
            .AddNiroAgentOrchestrator<OpenAIStub>(ProviderIds.OpenAI)
            .AddNiroAgentOrchestrator<GeminiStub>(ProviderIds.Gemini));

        var ex = Assert.Throws<InvalidOperationException>(() => sp.GetRequiredService<IAgentOrchestratorFactory>().Get());
        Assert.Contains(NiroAIConfiguration.DefaultChatProviderKey, ex.Message);
    }

    [Fact]
    public void Factory_UnknownProvider_ThrowsAndTryGetReturnsFalse()
    {
        using var sp = Build((s, c) => s.AddNiroAI(c).AddNiroAgentOrchestrator<OpenAIStub>(ProviderIds.OpenAI));
        var factory = sp.GetRequiredService<IAgentOrchestratorFactory>();

        var ex = Assert.Throws<InvalidOperationException>(() => factory.Get(ProviderIds.Anthropic));
        Assert.Contains("openai", ex.Message);
        Assert.False(factory.TryGet(ProviderIds.Anthropic, out var orchestrator));
        Assert.Null(orchestrator);
    }

    [Fact]
    public void Factory_ConfiguredDefaultNotRegistered_Throws()
    {
        using var sp = Build((s, c) => s.AddNiroAI(c).AddNiroAgentOrchestrator<OpenAIStub>(ProviderIds.OpenAI),
            new() { [NiroAIConfiguration.DefaultChatProviderKey] = ProviderIds.Anthropic });

        Assert.Throws<InvalidOperationException>(() => sp.GetRequiredService<IAgentOrchestratorFactory>().Get());
    }

    [Fact]
    public void AddNiroKeyed_FirstRegistrationWins_AndIsNotDuplicated()
    {
        using var sp = Build((s, c) => s
            .AddNiroAI(c)
            .AddNiroAI(c)
            .AddNiroAgentOrchestrator<OpenAIStub>(ProviderIds.OpenAI)
            .AddNiroAgentOrchestrator<OtherOpenAIStub>(ProviderIds.OpenAI));

        var factory = sp.GetRequiredService<IAgentOrchestratorFactory>();

        Assert.Equal([ProviderIds.OpenAI], factory.AvailableProviders);
        Assert.IsType<OpenAIStub>(factory.Get(ProviderIds.OpenAI));
        Assert.Single(sp.GetServices<NiroProviderRegistration>());
        Assert.Single(sp.GetServices<IAgentOrchestratorFactory>());
    }

    [Fact]
    public void AddNiroAI_IsIdempotent()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().Build();

        services.AddNiroAI(configuration).AddNiroAI(configuration);

        Assert.Single(services, d => d.ServiceType == typeof(IAgentOrchestratorFactory));
        Assert.Single(services, d => d.ServiceType == typeof(IGenerationProviderRegistry));
    }

    [Fact]
    public void AddNiroKeyed_FactoryOverload_RegistersKeyedSingleton()
    {
        var mock = new Mock<IAgentOrchestrator>();
        using var sp = Build((s, c) => s.AddNiroAI(c).AddNiroKeyed<IAgentOrchestrator>("custom", _ => mock.Object));

        var factory = sp.GetRequiredService<IAgentOrchestratorFactory>();

        Assert.Equal(["custom"], factory.AvailableProviders);
        Assert.Same(mock.Object, factory.Get("custom"));
    }

    [Fact]
    public void Registry_ResolvesGenerationProvidersByIdAndCapability()
    {
        using var sp = Build((s, c) => s
            .AddNiroAI(c)
            .AddNiroGenerationProvider<ImageProvider>(ProviderIds.OpenAI)
            .AddNiroGenerationProvider<VideoProvider>(ProviderIds.Gemini)
            .AddNiroAgentOrchestrator<OpenAIStub>(ProviderIds.OpenAI));

        var registry = sp.GetRequiredService<IGenerationProviderRegistry>();

        Assert.Equal(2, registry.Providers.Count);
        Assert.IsType<ImageProvider>(registry.Get("OpenAI"));
        Assert.IsType<VideoProvider>(registry.GetRequired(ProviderIds.Gemini));
        Assert.Null(registry.Get(ProviderIds.Anthropic));
        Assert.Throws<InvalidOperationException>(() => registry.GetRequired(ProviderIds.Anthropic));

        Assert.Equal(2, registry.FindSupporting(GenerationOperation.TextToImage).Count);
        Assert.IsType<VideoProvider>(Assert.Single(registry.FindSupporting(GenerationOperation.TextToVideo)));
        Assert.IsType<ImageProvider>(Assert.Single(registry.FindSupporting(GenerationOperation.ImageEdit)));
        Assert.Empty(registry.FindSupporting(GenerationOperation.ImageToVideo));
        Assert.IsType<ImageProvider>(Assert.Single(
            registry.FindSupporting(GenerationOperation.TextToImage, c => c.ImageOptions?.MaskEdit == true)));
    }

    [Fact]
    public void Registry_OnlyEnumeratesGenerationRegistrations()
    {
        using var sp = Build((s, c) => s.AddNiroAI(c).AddNiroAgentOrchestrator<OpenAIStub>(ProviderIds.OpenAI));

        Assert.Empty(sp.GetRequiredService<IGenerationProviderRegistry>().Providers);
        Assert.Equal([ProviderIds.OpenAI], sp.GetRequiredService<IAgentOrchestratorFactory>().AvailableProviders);
    }

    public sealed class TestProviderOptions : NiroProviderOptions;

    [Fact]
    public void AddNiroProviderOptions_BindsProviderSection()
    {
        using var sp = Build((s, c) => s.AddNiroProviderOptions<TestProviderOptions>(c, ProviderIds.OpenAI),
            new()
            {
                ["AI:OpenAI:ApiKey"] = "sk-test",
                ["AI:OpenAI:ChatModel"] = "gpt-test",
                ["AI:OpenAI:MaxOutputTokens"] = "256"
            });

        var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<TestProviderOptions>>().Value;

        Assert.Equal("sk-test", options.GetRequiredApiKey(ProviderIds.OpenAI));
        Assert.Equal("gpt-test", options.ChatModel);
        Assert.Equal(256, options.MaxOutputTokens);
    }

    [Fact]
    public void GetRequiredApiKey_Missing_ThrowsWithSectionName()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => new TestProviderOptions().GetRequiredApiKey(ProviderIds.Gemini));
        Assert.Contains("AI:Gemini:ApiKey", ex.Message);
    }
}
