namespace Niro.AI.Generation;

/// <summary>
/// Image/video generation provider, registered as a keyed service under <c>Capabilities.ProviderId</c>.
/// Implementations should not throw for provider failures; return <see cref="GenerationResult.Failed"/>
/// with an error from <see cref="GenerationErrors"/> (unsupported operations included).
/// </summary>
public interface IGenerationProvider
{
    ProviderCapabilities Capabilities { get; }

    Task<GenerationResult> SubmitAsync(GenerationRequest request, CancellationToken ct = default);

    /// <summary>
    /// Polls an async job by its <see cref="GenerationResult.ProviderJobId"/>. Sync providers may return Failed/unsupported.
    /// The result's <see cref="GenerationResult.JobId"/> equals the submit result's (both derive from the provider job id).
    /// </summary>
    Task<GenerationResult> CheckStatusAsync(string providerJobId, CancellationToken ct = default);
}

/// <summary>Resolves registered generation providers by id or capability. Routing/fallback policy belongs to the host.</summary>
public interface IGenerationProviderRegistry
{
    IReadOnlyList<IGenerationProvider> Providers { get; }

    IGenerationProvider? Get(string providerId);

    /// <exception cref="InvalidOperationException">No provider with that id is registered.</exception>
    IGenerationProvider GetRequired(string providerId);

    /// <summary>Providers that support <paramref name="operation"/> and match the optional capability filter.</summary>
    IReadOnlyList<IGenerationProvider> FindSupporting(GenerationOperation operation, Func<ProviderCapabilities, bool>? predicate = null);
}
