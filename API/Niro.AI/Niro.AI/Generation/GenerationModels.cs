using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;

namespace Niro.AI.Generation;

/// <summary>
/// An input or output asset. Providers return <see cref="Bytes"/> or a (possibly expiring) <see cref="Uri"/>;
/// uploading to durable storage and assigning <see cref="AssetId"/> is the host's job.
/// </summary>
public sealed record AssetRef
{
    public byte[]? Bytes { get; init; }
    public Uri? Uri { get; init; }
    public required string MimeType { get; init; }
    public string? AssetId { get; init; }

    public static AssetRef FromBytes(byte[] bytes, string mimeType) => new() { Bytes = bytes, MimeType = mimeType };

    public static AssetRef FromUri(Uri uri, string mimeType) => new() { Uri = uri, MimeType = mimeType };
}

public sealed record GenerationMetadata
{
    public string? ProjectId { get; init; }
    public string? LayerId { get; init; }
    public string? UserId { get; init; }
}

/// <summary>Normalized image/video generation request.</summary>
public sealed record GenerationRequest
{
    public required GenerationOperation Operation { get; init; }
    public required string Prompt { get; init; }
    public string? NegativePrompt { get; init; }

    /// <summary>e.g. <c>"1:1"</c>, <c>"16:9"</c>. Providers map to their nearest supported size.</summary>
    public string? AspectRatio { get; init; }

    public string? Quality { get; init; }

    /// <summary>Source image for edit / image-to-* operations.</summary>
    public AssetRef? ReferenceImage { get; init; }

    /// <summary>Mask for inpainting, in <see cref="MaskFormat"/>. Must match the provider's <see cref="ImageOptions.MaskFormat"/>.</summary>
    public AssetRef? MaskImage { get; init; }

    /// <summary>How <see cref="MaskImage"/> marks the edit area. Defaults to <see cref="Generation.MaskFormat.TransparentIsEdit"/>.</summary>
    public MaskFormat MaskFormat { get; init; } = MaskFormat.TransparentIsEdit;

    public int? DurationSec { get; init; }

    /// <summary>Number of outputs; null means 1.</summary>
    public int? Count { get; init; }

    /// <summary>Overrides the provider's configured image/video model.</summary>
    public string? Model { get; init; }

    public GenerationMetadata? Metadata { get; init; }

    /// <summary>Provider-specific extras; keys are matched case-insensitively (<see cref="ExtraExtensions.GetExtra"/>).</summary>
    public Dictionary<string, string>? Extra { get; init; }
}

[JsonConverter(typeof(JsonStringEnumConverter<GenerationStatus>))]
public enum GenerationStatus
{
    Queued,
    Processing,
    Succeeded,
    Failed
}

public sealed record GenerationError(string Code, string Message, bool Retryable);

/// <summary>
/// Result of <see cref="IGenerationProvider.SubmitAsync"/> / <see cref="IGenerationProvider.CheckStatusAsync"/>.
/// Sync providers return <see cref="GenerationStatus.Succeeded"/> from submit; async providers return
/// <see cref="GenerationStatus.Processing"/> with <see cref="ProviderJobId"/> to poll.
/// </summary>
public sealed record GenerationResult
{
    private readonly string? _jobId;
    private readonly string _randomJobId = NewJobId();

    /// <summary>
    /// Library correlation id. Unless set explicitly, results with a <see cref="ProviderJobId"/> get
    /// <see cref="JobIdFor"/>(<see cref="ProviderId"/>, <see cref="ProviderJobId"/>), so the submit result and every
    /// <see cref="IGenerationProvider.CheckStatusAsync"/> result of one async job share the same id. Results without a
    /// provider job id (sync providers, failures before submission) get a random id.
    /// </summary>
    public string JobId
    {
        get => _jobId ?? (ProviderJobId is { Length: > 0 } providerJobId ? JobIdFor(ProviderId, providerJobId) : _randomJobId);
        init => _jobId = value;
    }

    public required GenerationStatus Status { get; init; }
    public IReadOnlyList<AssetRef>? Outputs { get; init; }
    public required string ProviderId { get; init; }

    /// <summary>Provider handle for async jobs (e.g. a Veo operation name); pass it to <see cref="IGenerationProvider.CheckStatusAsync"/>.</summary>
    public string? ProviderJobId { get; init; }

    /// <summary>Debug only; never exposed to clients.</summary>
    [JsonIgnore]
    public object? ProviderRawResponse { get; init; }

    public GenerationError? Error { get; init; }

    public static string NewJobId() => Guid.NewGuid().ToString("N");

    /// <summary>Deterministic 32-hex-char id for an async provider job (first 16 bytes of SHA-256 of <c>providerId:providerJobId</c>).</summary>
    public static string JobIdFor(string providerId, string providerJobId)
    {
        ArgumentNullException.ThrowIfNull(providerId);
        ArgumentException.ThrowIfNullOrEmpty(providerJobId);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{providerId}:{providerJobId}"));
        return Convert.ToHexStringLower(hash, 0, 16);
    }

    public static GenerationResult Succeeded(string providerId, IReadOnlyList<AssetRef> outputs, object? raw = null) =>
        new() { Status = GenerationStatus.Succeeded, ProviderId = providerId, Outputs = outputs, ProviderRawResponse = raw };

    public static GenerationResult Processing(string providerId, string providerJobId, object? raw = null) =>
        new() { Status = GenerationStatus.Processing, ProviderId = providerId, ProviderJobId = providerJobId, ProviderRawResponse = raw };

    public static GenerationResult Failed(string providerId, GenerationError error, string? providerJobId = null, object? raw = null) =>
        new() { Status = GenerationStatus.Failed, ProviderId = providerId, Error = error, ProviderJobId = providerJobId, ProviderRawResponse = raw };
}

/// <summary>Maps provider failures to <see cref="GenerationError"/>. Retryable = HTTP 429, 5xx, timeouts and network errors.</summary>
public static class GenerationErrors
{
    public const string Unsupported = "unsupported_operation";
    public const string InvalidRequest = "invalid_request";
    public const string RateLimited = "rate_limited";
    public const string ProviderError = "provider_error";
    public const string Timeout = "timeout";
    public const string ContentBlocked = "content_blocked";
    public const string Unknown = "unknown";

    public static bool IsRetryableStatus(int statusCode) => statusCode == 429 || statusCode >= 500;

    /// <summary>For SDK exceptions that expose an HTTP status (e.g. OpenAI <c>ClientResultException.Status</c>).</summary>
    public static GenerationError FromStatus(int? statusCode, string message, string? code = null)
    {
        if (statusCode is null or 0) return new GenerationError(code ?? Unknown, message, false);
        var status = statusCode.Value;
        var defaultCode = status switch
        {
            429 => RateLimited,
            >= 500 => ProviderError,
            >= 400 => InvalidRequest,
            _ => Unknown
        };
        return new GenerationError(code ?? defaultCode, message, IsRetryableStatus(status));
    }

    /// <summary>
    /// Handles <see cref="HttpRequestException"/>, timeouts and generic exceptions. Providers pass SDK status codes via
    /// <paramref name="statusCode"/>. Let caller cancellation (<see cref="OperationCanceledException"/> with a cancelled token) propagate instead.
    /// </summary>
    public static GenerationError FromException(Exception ex, int? statusCode = null) => ex switch
    {
        _ when statusCode is not null => FromStatus(statusCode, ex.Message),
        HttpRequestException { StatusCode: { } s } => FromStatus((int)s, ex.Message),
        HttpRequestException => new GenerationError(ProviderError, ex.Message, true),
        TimeoutException or TaskCanceledException => new GenerationError(Timeout, ex.Message, true),
        NotSupportedException => new GenerationError(Unsupported, ex.Message, false),
        ArgumentException => new GenerationError(InvalidRequest, ex.Message, false),
        _ => new GenerationError(Unknown, ex.Message, false)
    };

    public static GenerationError UnsupportedOperation(string providerId, GenerationOperation operation) =>
        new(Unsupported, $"Provider '{providerId}' does not support {operation}.", false);

    /// <summary>
    /// Returns an <see cref="InvalidRequest"/> error when <paramref name="request"/> has a mask whose format differs from
    /// the provider's <see cref="ImageOptions.MaskFormat"/>; null when there is no mask or the provider declares no format.
    /// </summary>
    public static GenerationError? MaskFormatMismatch(ProviderCapabilities capabilities, GenerationRequest request)
    {
        ArgumentNullException.ThrowIfNull(capabilities);
        ArgumentNullException.ThrowIfNull(request);
        if (request.MaskImage is null || capabilities.ImageOptions?.MaskFormat is not { } expected || expected == request.MaskFormat)
            return null;

        return new GenerationError(InvalidRequest,
            $"Provider '{capabilities.ProviderId}' expects a {expected} mask but the request supplies {request.MaskFormat}. " +
            $"Convert the mask before submitting and set {nameof(GenerationRequest.MaskFormat)} = {expected}.", false);
    }
}
