using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Niro.AI.Tests.Integration;

internal static class ProviderTestHost
{
    public const string OpenAIKeyVariable = "NIRO_AI_OPENAI_KEY";
    public const string GeminiKeyVariable = "NIRO_AI_GEMINI_KEY";
    public const string AnthropicKeyVariable = "NIRO_AI_ANTHROPIC_KEY";
    public const string DeepSeekKeyVariable = "NIRO_AI_DEEPSEEK_KEY";

    /// <summary>Builds a validated container from in-memory <c>AI:*</c> settings.</summary>
    public static ServiceProvider Build(Func<IServiceCollection, IConfiguration, IServiceCollection> register, Dictionary<string, string?> config)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(config).Build();
        var services = new ServiceCollection().AddLogging();
        register(services, configuration);
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    public static Dictionary<string, string?> ApiKeyConfig(string section, string apiKey) =>
        new() { [$"AI:{section}:ApiKey"] = apiKey };
}
