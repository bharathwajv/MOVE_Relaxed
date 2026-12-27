using Microsoft.Extensions.DependencyInjection;
using Niro.AI.Generation;

namespace Niro.AI.DependencyInjection;

internal sealed class GenerationProviderRegistry : IGenerationProviderRegistry
{
    private readonly Lazy<Dictionary<string, IGenerationProvider>> _providers;

    public GenerationProviderRegistry(IServiceProvider services, IEnumerable<NiroProviderRegistration> registrations)
    {
        var ids = registrations
            .Where(r => r.ServiceType == typeof(IGenerationProvider))
            .Select(r => r.ProviderId)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        _providers = new Lazy<Dictionary<string, IGenerationProvider>>(() => ids.ToDictionary(
            id => id,
            id => services.GetRequiredKeyedService<IGenerationProvider>(id),
            StringComparer.OrdinalIgnoreCase));
    }

    public IReadOnlyList<IGenerationProvider> Providers => _providers.Value.Values.ToList();

    public IGenerationProvider? Get(string providerId) =>
        _providers.Value.GetValueOrDefault(providerId);

    public IGenerationProvider GetRequired(string providerId) =>
        Get(providerId) ?? throw new InvalidOperationException(
            $"No generation provider registered for '{providerId}'. Available: [{string.Join(", ", _providers.Value.Keys)}].");

    public IReadOnlyList<IGenerationProvider> FindSupporting(
        GenerationOperation operation, Func<ProviderCapabilities, bool>? predicate = null) =>
        _providers.Value.Values
            .Where(p => p.Capabilities.Supports(operation) && (predicate?.Invoke(p.Capabilities) ?? true))
            .ToList();
}
