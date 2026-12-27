namespace Niro.AI.DependencyInjection;

/// <summary>
/// Records that a keyed <paramref name="ServiceType"/> is registered under <paramref name="ProviderId"/>,
/// so the orchestrator factory and generation registry can enumerate keys. Added by the <c>AddNiro*</c> helpers.
/// </summary>
public sealed record NiroProviderRegistration(Type ServiceType, string ProviderId);
