using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Niro.AI;
using Niro.AI.Classifications;

namespace Niro.AI.Jev;

public sealed class JevClassification(
    IOptions<JevProviderOptions> options,
    [FromKeyedServices(ProviderIds.Jev)] JevClient client) : IClassification
{
    private readonly JevProviderOptions _options = options.Value;

    public string ProviderId => ProviderIds.Jev;

    public async Task<ClassificationResult> ClassifyAsync(ClassificationRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var model = string.IsNullOrWhiteSpace(request.Model) ? _options.Model : request.Model;
        if (string.IsNullOrWhiteSpace(model))
            model = JevProviderOptions.DefaultModel;

        using var response = await client.PostSystemOneAsync(JevMapping.ToBody(request, model), ct).ConfigureAwait(false);
        return JevMapping.ToResult(ProviderId, response.Json.RootElement, response.RequestId);
    }
}
