using Anthropic;

namespace Niro.AI.Anthropic;

/// <summary>Builds the <see cref="AnthropicClient"/> shared by all Anthropic services (registered keyed under <see cref="ProviderIds.Anthropic"/>).</summary>
public static class AnthropicClientFactory
{
    public static AnthropicClient Create(AnthropicProviderOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var apiKey = options.GetRequiredApiKey(ProviderIds.Anthropic);
        if (string.IsNullOrWhiteSpace(options.BaseUrl)) return new AnthropicClient(apiKey);

        var baseUrl = options.BaseUrl.EndsWith('/') ? options.BaseUrl : options.BaseUrl + "/";
        return new AnthropicClient(
            httpClient: null,
            baseUri: new Uri(baseUrl),
            authorizations: [new EndPointAuthorization { Type = "ApiKey", Location = "Header", Name = "x-api-key", Value = apiKey }]);
    }
}
