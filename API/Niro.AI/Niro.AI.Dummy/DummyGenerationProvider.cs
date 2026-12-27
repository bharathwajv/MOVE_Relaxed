using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Niro.AI.Generation;

namespace Niro.AI.Dummy;

/// <summary>
/// Stand-in image and video provider. Images finish inside <see cref="SubmitAsync"/> with a 1×1 PNG.
/// Video returns <see cref="GenerationStatus.Processing"/> and completes on <see cref="CheckStatusAsync"/>.
/// </summary>
public sealed class DummyGenerationProvider(IOptions<DummyProviderOptions> options) : IGenerationProvider
{
    public const string VideoJobPrefix = "dummy-video-";

    /// <summary>1×1 PNG. Real enough for clients that decode the bytes.</summary>
    private static readonly byte[] PixelPng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");

    private readonly DummyProviderOptions _options = options.Value;
    private readonly ConcurrentDictionary<string, GenerationResult> _videos = new(StringComparer.Ordinal);

    public ProviderCapabilities Capabilities { get; } = new()
    {
        ProviderId = ProviderIds.Dummy,
        Modalities = [GenerationModality.Image, GenerationModality.Video],
        Operations = new ProviderOperations
        {
            TextToImage = true,
            ImageEdit = true,
            ImageToImage = true,
            TextToVideo = true,
            ImageToVideo = true
        },
        ImageOptions = new ImageOptions
        {
            AspectRatios = ["1:1", "16:9", "9:16"],
            QualityTiers = ["standard"],
            MaxImagesPerCall = 4,
            AnnotationEdit = true,
            MaskEdit = true,
            MaskFormat = MaskFormat.TransparentIsEdit
        },
        VideoOptions = new VideoOptions
        {
            MaxDurationSec = 8,
            AspectRatios = ["16:9", "9:16"],
            Resolutions = ["720p"],
            MaxVideosPerCall = 1
        },
        CostModel = new CostModel { Unit = CostUnit.PerCall, MarkupPct = 0 }
    };

    public async Task<GenerationResult> SubmitAsync(GenerationRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        await DummySimulator.DelayAsync(_options.SimulatedDelayMs, ct).ConfigureAwait(false);

        if (!Capabilities.Supports(request.Operation))
            return GenerationResult.Failed(ProviderIds.Dummy, GenerationErrors.UnsupportedOperation(ProviderIds.Dummy, request.Operation));
        if (GenerationErrors.MaskFormatMismatch(Capabilities, request) is { } maskError)
            return GenerationResult.Failed(ProviderIds.Dummy, maskError);
        if (NeedsReference(request.Operation) && request.ReferenceImage is null)
            return GenerationResult.Failed(ProviderIds.Dummy, new GenerationError(
                GenerationErrors.InvalidRequest, $"{request.Operation} requires ReferenceImage.", false));

        return request.Operation is GenerationOperation.TextToVideo or GenerationOperation.ImageToVideo
            ? QueueVideo(request)
            : Images(request);
    }

    public Task<GenerationResult> CheckStatusAsync(string providerJobId, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerJobId);
        if (_videos.TryGetValue(providerJobId, out var job))
            return Task.FromResult(job);

        if (providerJobId.StartsWith(VideoJobPrefix, StringComparison.Ordinal))
            return Task.FromResult(GenerationResult.Failed(ProviderIds.Dummy, new GenerationError(
                GenerationErrors.InvalidRequest, $"Unknown dummy video job '{providerJobId}'.", false)));

        return Task.FromResult(GenerationResult.Failed(ProviderIds.Dummy, new GenerationError(
            GenerationErrors.Unsupported,
            "Dummy image jobs finish inside SubmitAsync. Poll only video ProviderJobIds.",
            false)));
    }

    private GenerationResult QueueVideo(GenerationRequest request)
    {
        var providerJobId = VideoJobPrefix + Guid.NewGuid().ToString("N");
        var model = request.Model ?? _options.VideoModel ?? DummyProviderOptions.DefaultVideoModel;
        var completed = GenerationResult.Succeeded(ProviderIds.Dummy,
        [
            AssetRef.FromUri(new Uri($"https://example.com/dummy/{providerJobId}.mp4"), "video/mp4") with
            {
                AssetId = AssetId(request.Prompt, model)
            }
        ]) with
        {
            ProviderJobId = providerJobId
        };

        _videos[providerJobId] = completed;
        return GenerationResult.Processing(ProviderIds.Dummy, providerJobId);
    }

    private GenerationResult Images(GenerationRequest request)
    {
        var count = Math.Clamp(request.Count ?? 1, 1, Capabilities.ImageOptions?.MaxImagesPerCall ?? 1);
        var model = request.Model ?? _options.ImageModel ?? DummyProviderOptions.DefaultImageModel;
        var outputs = new List<AssetRef>(count);
        for (var i = 0; i < count; i++)
        {
            outputs.Add(AssetRef.FromBytes(PixelPng, "image/png") with
            {
                AssetId = AssetId(request.Prompt, $"{model}:{i}")
            });
        }

        return GenerationResult.Succeeded(ProviderIds.Dummy, outputs);
    }

    private static bool NeedsReference(GenerationOperation operation) =>
        operation is GenerationOperation.ImageEdit or GenerationOperation.ImageToImage or GenerationOperation.ImageToVideo;

    private static string AssetId(string prompt, string salt)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(prompt + "|" + salt));
        return "dummy-" + Convert.ToHexString(hash)[..8].ToLowerInvariant();
    }
}
