using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Niro.AI.Agent;

namespace Niro.AI.DependencyInjection;

internal sealed class AgentOrchestratorFactory(
    IServiceProvider services,
    IEnumerable<NiroProviderRegistration> registrations,
    IOptions<NiroAIOptions> options) : IAgentOrchestratorFactory
{
    private readonly string[] _providers = registrations
        .Where(r => r.ServiceType == typeof(IAgentOrchestrator))
        .Select(r => r.ProviderId)
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToArray();

    public IReadOnlyList<string> AvailableProviders => _providers;

    public IAgentOrchestrator Get(string? providerId = null)
    {
        var id = string.IsNullOrWhiteSpace(providerId) ? ResolveDefaultId() : providerId;
        return TryGet(id, out var orchestrator)
            ? orchestrator!
            : throw new InvalidOperationException(
                $"No AI orchestrator registered for provider '{id}'. Available: [{string.Join(", ", _providers)}].");
    }

    public bool TryGet(string providerId, out IAgentOrchestrator? orchestrator)
    {
        var key = _providers.FirstOrDefault(p => string.Equals(p, providerId, StringComparison.OrdinalIgnoreCase));
        orchestrator = key is null ? null : services.GetKeyedService<IAgentOrchestrator>(key);
        return orchestrator is not null;
    }

    private string ResolveDefaultId()
    {
        var configured = options.Value.DefaultChatProvider;
        if (!string.IsNullOrWhiteSpace(configured)) return configured;
        if (_providers.Length == 1) return _providers[0];
        throw new InvalidOperationException(
            $"No AI provider specified and '{NiroAIConfiguration.DefaultChatProviderKey}' is not set. " +
            $"Available: [{string.Join(", ", _providers)}].");
    }
}
