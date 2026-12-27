using DeepSeek.Core;

namespace Niro.AI.DeepSeek;

/// <summary>Builds the <see cref="DeepSeekClient"/> shared by all DeepSeek services (registered keyed under <see cref="ProviderIds.DeepSeek"/>).</summary>
public static class DeepSeekClientFactory
{
    public static DeepSeekClient Create(DeepSeekProviderOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrWhiteSpace(options.BaseUrl))
        {
            var client = new DeepSeekClient(options.GetRequiredApiKey(ProviderIds.DeepSeek));
            if (options.TimeoutSeconds is int seconds) client.SetTimeout(seconds);
            return client;
        }

        var baseUrl = options.BaseUrl.EndsWith('/') ? options.BaseUrl : options.BaseUrl + "/";
        var http = new HttpClient
        {
            BaseAddress = new Uri(baseUrl),
            Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds ?? 120)
        };
        return string.IsNullOrWhiteSpace(options.ApiKey)
            ? new DeepSeekClient(http)
            : new DeepSeekClient(http, options.ApiKey);
    }
}
