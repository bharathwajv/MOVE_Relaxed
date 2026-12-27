using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Niro.AI;

namespace Niro.AI.Jev;

/// <summary>Posts one System One body to <c>POST /v1/systemone</c>. Owns its <see cref="HttpClient"/>.</summary>
public sealed class JevClient : IDisposable
{
    public const string RequestIdHeader = "x-typesafe-request-id";

    private readonly HttpClient _http;

    public JevClient(JevProviderOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var root = string.IsNullOrWhiteSpace(options.BaseUrl) ? JevProviderOptions.DefaultBaseUrl : options.BaseUrl.Trim();
        if (!root.EndsWith('/')) root += "/";

        _http = new HttpClient
        {
            BaseAddress = new Uri(root),
            Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds > 0 ? options.TimeoutSeconds : 10)
        };
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.GetRequiredApiKey(ProviderIds.Jev));
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("Niro.AI.Jev");
    }

    public async Task<JevHttpResult> PostSystemOneAsync(JsonObject body, CancellationToken ct)
    {
        using var content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
        using var response = await _http.PostAsync("v1/systemone", content, ct).ConfigureAwait(false);
        var json = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        response.Headers.TryGetValues(RequestIdHeader, out var requestIds);
        var requestId = requestIds?.FirstOrDefault();

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                $"Jev System One failed ({(int)response.StatusCode} {response.ReasonPhrase}). {Trim(json)}");

        return new JevHttpResult(JsonDocument.Parse(json), requestId);
    }

    public void Dispose() => _http.Dispose();

    private static string Trim(string json) => json.Length <= 500 ? json : json[..500];
}

public sealed class JevHttpResult(JsonDocument json, string? requestId) : IDisposable
{
    public JsonDocument Json { get; } = json;
    public string? RequestId { get; } = requestId;

    public void Dispose() => Json.Dispose();
}
