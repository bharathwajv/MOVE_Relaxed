using Niro.AI;

namespace Niro.AI.Jev;

/// <summary>
/// Jev options, bound from <c>AI:Jev</c>. Jev is a classification API (System One), so chat, embedding and
/// generation model settings are unused.
/// </summary>
public sealed class JevProviderOptions : NiroProviderOptions
{
    public const string DefaultModel = "jev-latest";
    public const string DefaultBaseUrl = "https://api.typesafe.ai";

    /// <summary>Model sent when the request does not set one. Default <c>jev-latest</c>.</summary>
    public string Model { get; set; } = DefaultModel;

    /// <summary>API root. The client appends <c>v1/systemone</c>. Null means <see cref="DefaultBaseUrl"/>.</summary>
    public string? BaseUrl { get; set; }

    /// <summary>HttpClient timeout in seconds. Default 10.</summary>
    public int TimeoutSeconds { get; set; } = 10;
}
