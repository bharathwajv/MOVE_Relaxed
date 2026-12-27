using System.Globalization;
using System.Text.Json;
using Google.GenAI;
using Google.GenAI.Types;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Niro.AI.Generation;
using Image = Google.GenAI.Types.Image;

namespace Niro.AI.Gemini;

/// <summary>
/// Gemini image/video generation:
/// <list type="bullet">
/// <item>TextToImage: Imagen (<c>GenerateImagesAsync</c>, <see cref="NiroProviderOptions.ImageModel"/>); ratios in <see cref="ImageOptions.AspectRatios"/>.</item>
/// <item>ImageEdit without a mask and ImageToImage: a Gemini image model (<c>GenerateContentAsync</c> with IMAGE output,
/// <see cref="GeminiProviderOptions.ImageEditModel"/>); ratios in <see cref="ImageOptions.EditAspectRatios"/>.</item>
/// <item>ImageEdit with a mask: Imagen <c>EditImageAsync</c>, enterprise only (<see cref="GeminiProviderOptions.MaskEditModel"/>);
/// output keeps the reference image's ratio. Imagen reads the mask as white = area to edit, so requests must set
/// <see cref="MaskFormat.WhiteIsEdit"/> (checked before routing, as in OpenAI); the mask is passed through unchanged.</item>
/// <item>TextToVideo/ImageToVideo: Veo (<c>GenerateVideosAsync</c>), async; poll with <see cref="CheckStatusAsync"/>.
/// <see cref="GenerationRequest.Count"/> is clamped to <see cref="VideoOptions.MaxVideosPerCall"/>.</item>
/// </list>
/// Reads <see cref="GenerationRequest.Extra"/> keys (case-insensitive) <c>editMode</c> (Imagen edit mode, e.g.
/// <c>EDIT_MODE_INPAINT_REMOVAL</c>), <c>resolution</c> (Veo) and <c>generateAudio</c> (Veo).
/// </summary>
public sealed class GeminiGenerationProvider : IGenerationProvider
{
    public const string EditModeExtra = "editMode";
    public const string ResolutionExtra = "resolution";
    public const string GenerateAudioExtra = "generateAudio";

    private const string ImageModality = "IMAGE";
    private const string DefaultImageMimeType = "image/png";
    private const string DefaultVideoMimeType = "video/mp4";
    private const int MaxImagesPerCall = 4;
    private const int MaxVideoDurationSec = 8;

    private static readonly string[] ImagenAspectRatios = ["1:1", "3:4", "4:3", "9:16", "16:9"];
    private static readonly string[] GeminiImageAspectRatios = ["1:1", "2:3", "3:2", "3:4", "4:3", "4:5", "5:4", "9:16", "16:9", "21:9"];
    private static readonly string[] VideoAspectRatios = ["16:9", "9:16"];
    private static readonly string[] VideoResolutions = ["720p", "1080p"];
    private static readonly string[] QualityTiers = ["standard", "high"];

    private readonly Client _client;
    private readonly GeminiProviderOptions _options;
    private readonly ILogger<GeminiGenerationProvider> _logger;

    public GeminiGenerationProvider(
        [FromKeyedServices(ProviderIds.Gemini)] Client client,
        IOptions<GeminiProviderOptions> options,
        ILogger<GeminiGenerationProvider> logger)
    {
        _client = client;
        _options = options.Value;
        _logger = logger;
        Capabilities = new ProviderCapabilities
        {
            ProviderId = ProviderIds.Gemini,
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
                AspectRatios = ImagenAspectRatios,
                EditAspectRatios = GeminiImageAspectRatios,
                QualityTiers = QualityTiers,
                MaxImagesPerCall = MaxImagesPerCall,
                AnnotationEdit = true,
                MaskEdit = _options.Enterprise,
                MaskFormat = _options.Enterprise ? MaskFormat.WhiteIsEdit : null
            },
            VideoOptions = new VideoOptions
            {
                MaxDurationSec = MaxVideoDurationSec,
                AspectRatios = VideoAspectRatios,
                Resolutions = VideoResolutions,
                MaxVideosPerCall = MaxVideosPerCall(_options.VideoModel)
            },
            CostModel = new CostModel { Unit = CostUnit.PerCall }
        };
    }

    public ProviderCapabilities Capabilities { get; }

    private static string ProviderId => ProviderIds.Gemini;

    public async Task<GenerationResult> SubmitAsync(GenerationRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!Capabilities.Supports(request.Operation))
            return GenerationResult.Failed(ProviderId, GenerationErrors.UnsupportedOperation(ProviderId, request.Operation));
        if (GenerationErrors.MaskFormatMismatch(Capabilities, request) is { } maskError)
            return GenerationResult.Failed(ProviderId, maskError);

        try
        {
            return request.Operation switch
            {
                GenerationOperation.TextToImage => await GenerateImagesAsync(request, ct).ConfigureAwait(false),
                GenerationOperation.ImageEdit when request.MaskImage is not null => await MaskEditAsync(request, ct).ConfigureAwait(false),
                GenerationOperation.ImageEdit or GenerationOperation.ImageToImage => await GenerateImageContentAsync(request, ct).ConfigureAwait(false),
                GenerationOperation.TextToVideo or GenerationOperation.ImageToVideo => await GenerateVideosAsync(request, ct).ConfigureAwait(false),
                _ => GenerationResult.Failed(ProviderId, GenerationErrors.UnsupportedOperation(ProviderId, request.Operation))
            };
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Niro.AI {Provider} {Operation} failed", ProviderId, request.Operation);
            return GenerationResult.Failed(ProviderId, ToError(ex));
        }
    }

    public async Task<GenerationResult> CheckStatusAsync(string providerJobId, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerJobId);
        try
        {
            var operation = await _client.Operations
                .GetAsync(new GenerateVideosOperation { Name = providerJobId }, null, ct)
                .ConfigureAwait(false);
            return await ToVideoResultAsync(operation, ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Niro.AI {Provider} status check for {JobId} failed", ProviderId, providerJobId);
            return GenerationResult.Failed(ProviderId, ToError(ex), providerJobId);
        }
    }

    private async Task<GenerationResult> GenerateImagesAsync(GenerationRequest request, CancellationToken ct)
    {
        var config = new GenerateImagesConfig
        {
            NumberOfImages = ImageCount(request),
            AspectRatio = NearestAspectRatio(request.AspectRatio, ImagenAspectRatios),
            NegativePrompt = request.NegativePrompt,
            ImageSize = IsHighQuality(request.Quality) ? "2K" : null
        };

        var response = await _client.Models
            .GenerateImagesAsync(request.Model ?? _options.ImageModel!, request.Prompt, config, ct)
            .ConfigureAwait(false);
        return ToImageResult(response.GeneratedImages, response);
    }

    private async Task<GenerationResult> MaskEditAsync(GenerationRequest request, CancellationToken ct)
    {
        if (!_options.Enterprise)
            return GenerationResult.Failed(ProviderId, new GenerationError(GenerationErrors.Unsupported,
                "Gemini mask edits require enterprise mode (AI:Gemini:Enterprise = true).", false));
        if (request.ReferenceImage is null)
            return GenerationResult.Failed(ProviderId, InvalidRequest("ImageEdit requires ReferenceImage."));

        List<IReferenceImage> references =
        [
            new RawReferenceImage { ReferenceId = 1, ReferenceImage = ToImage(request.ReferenceImage) },
            new MaskReferenceImage
            {
                ReferenceId = 2,
                ReferenceImage = ToImage(request.MaskImage!),
                Config = new MaskReferenceConfig { MaskMode = MaskReferenceMode.MaskModeUserProvided }
            }
        ];
        var config = new EditImageConfig
        {
            EditMode = request.Extra.GetExtra(EditModeExtra) is { } mode
                ? EditMode.FromString(mode)
                : EditMode.EditModeInpaintInsertion,
            NumberOfImages = ImageCount(request),
            NegativePrompt = request.NegativePrompt
        };

        var response = await _client.Models
            .EditImageAsync(request.Model ?? _options.MaskEditModel!, request.Prompt, references, config, ct)
            .ConfigureAwait(false);
        return ToImageResult(response.GeneratedImages, response);
    }

    /// <summary>Annotation edit / image-to-image: reference image + instruction to a Gemini image model, one call per output.</summary>
    private async Task<GenerationResult> GenerateImageContentAsync(GenerationRequest request, CancellationToken ct)
    {
        if (request.ReferenceImage is null)
            return GenerationResult.Failed(ProviderId, InvalidRequest($"{request.Operation} requires ReferenceImage."));

        var prompt = string.IsNullOrWhiteSpace(request.NegativePrompt)
            ? request.Prompt
            : $"{request.Prompt}\n\nAvoid: {request.NegativePrompt}";
        var content = new Content
        {
            Role = GeminiMapper.UserRole,
            Parts = [ToPart(request.ReferenceImage), Part.FromText(prompt)]
        };
        var config = new GenerateContentConfig
        {
            ResponseModalities = [ImageModality],
            ImageConfig = request.AspectRatio is null
                ? null
                : new ImageConfig { AspectRatio = NearestAspectRatio(request.AspectRatio, GeminiImageAspectRatios) }
        };
        var model = request.Model ?? _options.ImageEditModel!;

        var responses = await Task.WhenAll(Enumerable.Range(0, ImageCount(request))
                .Select(_ => _client.Models.GenerateContentAsync(model, content, config, ct)))
            .ConfigureAwait(false);

        var outputs = responses
            .SelectMany(r => r.Candidates?.FirstOrDefault()?.Content?.Parts ?? [])
            .Where(p => p.InlineData is { Data.Length: > 0 } blob && (blob.MimeType?.StartsWith("image/", StringComparison.Ordinal) ?? true))
            .Select(p => AssetRef.FromBytes(p.InlineData!.Data!, p.InlineData.MimeType ?? DefaultImageMimeType))
            .ToList();
        if (outputs.Count > 0) return GenerationResult.Succeeded(ProviderId, outputs, responses);

        var reason = responses.Select(GeminiMapper.FinishReason).FirstOrDefault(r => r is not null);
        var text = responses.Select(GeminiMapper.ResponseText).FirstOrDefault(t => t.Length > 0);
        return GenerationResult.Failed(ProviderId, new GenerationError(GenerationErrors.ContentBlocked,
            $"Gemini returned no image (finish reason: {reason ?? "none"}). {text}".Trim(), false), raw: responses);
    }

    private async Task<GenerationResult> GenerateVideosAsync(GenerationRequest request, CancellationToken ct)
    {
        Image? image = null;
        if (request.Operation == GenerationOperation.ImageToVideo)
        {
            if (request.ReferenceImage is null)
                return GenerationResult.Failed(ProviderId, InvalidRequest("ImageToVideo requires ReferenceImage."));
            image = ToImage(request.ReferenceImage);
        }

        var model = request.Model ?? _options.VideoModel!;
        var resolution = request.Extra.GetExtra(ResolutionExtra)
                         ?? VideoResolutions.FirstOrDefault(r => string.Equals(r, request.Quality, StringComparison.OrdinalIgnoreCase));
        var config = new GenerateVideosConfig
        {
            NumberOfVideos = VideoCount(request.Count, model),
            DurationSeconds = request.DurationSec is { } d ? Math.Clamp(d, 1, MaxVideoDurationSec) : null,
            AspectRatio = NearestAspectRatio(request.AspectRatio, VideoAspectRatios),
            Resolution = resolution,
            NegativePrompt = request.NegativePrompt,
            GenerateAudio = request.Extra.TryGetExtra<bool>(GenerateAudioExtra, out var audio) ? audio : null
        };

        var operation = await _client.Models
            .GenerateVideosAsync(model, new GenerateVideosSource { Prompt = request.Prompt, Image = image }, config, ct)
            .ConfigureAwait(false);

        if (operation.Done == true) return await ToVideoResultAsync(operation, ct).ConfigureAwait(false);
        return string.IsNullOrEmpty(operation.Name)
            ? GenerationResult.Failed(ProviderId, new GenerationError(GenerationErrors.ProviderError, "Veo returned no operation name.", true), raw: operation)
            : GenerationResult.Processing(ProviderId, operation.Name, operation);
    }

    private async Task<GenerationResult> ToVideoResultAsync(GenerateVideosOperation operation, CancellationToken ct)
    {
        var jobId = operation.Name;
        if (operation.Error is { Count: > 0 } error)
            return GenerationResult.Failed(ProviderId, OperationError(error), jobId, operation);
        if (operation.Done != true)
            return GenerationResult.Processing(ProviderId, jobId ?? string.Empty, operation);

        var videos = operation.Response?.GeneratedVideos?.Select(v => v.Video).OfType<Video>().ToList() ?? [];
        if (videos.Count == 0)
        {
            var reasons = operation.Response?.RaiMediaFilteredReasons is { Count: > 0 } r ? string.Join("; ", r) : "no videos returned";
            return GenerationResult.Failed(ProviderId, new GenerationError(GenerationErrors.ContentBlocked, $"Veo: {reasons}.", false), jobId, operation);
        }

        var outputs = new List<AssetRef>(videos.Count);
        foreach (var video in videos)
            outputs.Add(await ToVideoAssetAsync(video, ct).ConfigureAwait(false));

        return GenerationResult.Succeeded(ProviderId, outputs, operation) with { ProviderJobId = jobId };
    }

    /// <summary>
    /// Developer API video URIs need the API key to fetch, so they are downloaded to bytes here.
    /// Enterprise results are bytes or <c>gs://</c> URIs and are returned as-is.
    /// </summary>
    private async Task<AssetRef> ToVideoAssetAsync(Video video, CancellationToken ct)
    {
        var mimeType = video.MimeType ?? DefaultVideoMimeType;
        if (video.VideoBytes is { Length: > 0 } bytes) return AssetRef.FromBytes(bytes, mimeType);
        if (string.IsNullOrEmpty(video.Uri)) throw new InvalidOperationException("Veo returned a video without bytes or URI.");

        if (!_options.Enterprise)
        {
            await using var stream = await _client.Files.DownloadAsync(video, null, ct).ConfigureAwait(false);
            using var buffer = new MemoryStream();
            await stream.CopyToAsync(buffer, ct).ConfigureAwait(false);
            return AssetRef.FromBytes(buffer.ToArray(), mimeType);
        }

        return AssetRef.FromUri(new Uri(video.Uri), mimeType);
    }

    private GenerationResult ToImageResult(List<GeneratedImage>? images, object raw)
    {
        var outputs = (images ?? [])
            .Where(i => i.Image is not null && (i.Image.ImageBytes is { Length: > 0 } || !string.IsNullOrEmpty(i.Image.GcsUri)))
            .Select(i => i.Image!.ImageBytes is { Length: > 0 } bytes
                ? AssetRef.FromBytes(bytes, i.Image.MimeType ?? DefaultImageMimeType)
                : AssetRef.FromUri(new Uri(i.Image.GcsUri!), i.Image.MimeType ?? DefaultImageMimeType))
            .ToList();
        if (outputs.Count > 0) return GenerationResult.Succeeded(ProviderId, outputs, raw);

        var reason = images?.Select(i => i.RaiFilteredReason).FirstOrDefault(r => !string.IsNullOrEmpty(r)) ?? "no images returned";
        return GenerationResult.Failed(ProviderId, new GenerationError(GenerationErrors.ContentBlocked, $"Imagen: {reason}", false), raw: raw);
    }

    private static Image ToImage(AssetRef asset) =>
        asset.Bytes is { Length: > 0 } bytes
            ? new Image { ImageBytes = bytes, MimeType = asset.MimeType }
            : new Image { GcsUri = RequireUri(asset).ToString(), MimeType = asset.MimeType };

    private static Part ToPart(AssetRef asset) =>
        asset.Bytes is { Length: > 0 } bytes
            ? Part.FromBytes(bytes, asset.MimeType)
            : Part.FromUri(RequireUri(asset).ToString(), asset.MimeType);

    private static Uri RequireUri(AssetRef asset) =>
        asset.Uri ?? throw new ArgumentException("Asset has neither Bytes nor Uri.", nameof(asset));

    private static int ImageCount(GenerationRequest request) => Math.Clamp(request.Count ?? 1, 1, MaxImagesPerCall);

    /// <summary>
    /// Videos per Veo request: enterprise <c>sampleCount</c> allows 1-4; the Developer API allows 1-2 for Veo 2 and 1 for Veo 3+.
    /// </summary>
    internal int MaxVideosPerCall(string? model) =>
        _options.Enterprise ? 4
        : model?.StartsWith("veo-2", StringComparison.OrdinalIgnoreCase) == true ? 2
        : 1;

    /// <summary>Clamps <see cref="GenerationRequest.Count"/> to <see cref="MaxVideosPerCall"/>; null lets the API default to 1.</summary>
    internal int? VideoCount(int? count, string? model) => count is > 0 ? Math.Min(count.Value, MaxVideosPerCall(model)) : null;

    private static bool IsHighQuality(string? quality) =>
        quality is not null && (quality.Equals("high", StringComparison.OrdinalIgnoreCase) || quality.Equals("2K", StringComparison.OrdinalIgnoreCase));

    /// <summary>Returns the supported ratio closest to <paramref name="requested"/>, or null to use the model default.</summary>
    internal static string? NearestAspectRatio(string? requested, IReadOnlyList<string> supported)
    {
        if (string.IsNullOrWhiteSpace(requested)) return null;
        if (supported.Contains(requested)) return requested;
        if (ParseRatio(requested) is not { } target) return null;
        return supported.MinBy(s => Math.Abs(Math.Log(ParseRatio(s)!.Value / target)));
    }

    private static double? ParseRatio(string ratio)
    {
        var parts = ratio.Split(':', 'x', '/');
        return parts.Length == 2
               && double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var w)
               && double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var h)
               && w > 0 && h > 0
            ? w / h
            : null;
    }

    /// <summary>SDK <see cref="ApiException"/> carries the HTTP status; its base <c>HttpRequestException.StatusCode</c> is not set.</summary>
    private static GenerationError ToError(Exception ex) =>
        GenerationErrors.FromException(ex, ex is ApiException { StatusCode: > 0 } api ? api.StatusCode : null);

    private static GenerationError InvalidRequest(string message) => new(GenerationErrors.InvalidRequest, message, false);

    /// <summary>Maps a long-running operation error (<c>google.rpc.Status</c>: gRPC <c>code</c> + <c>message</c>).</summary>
    private static GenerationError OperationError(Dictionary<string, object> error)
    {
        var code = error.GetValueOrDefault("code") switch
        {
            JsonElement { ValueKind: JsonValueKind.Number } e when e.TryGetInt32(out var i) => i,
            int i => i,
            long l => (int)l,
            _ => (int?)null
        };
        var message = error.GetValueOrDefault("message")?.ToString() ?? "Veo operation failed.";
        return code switch
        {
            3 or 9 or 11 => new GenerationError(GenerationErrors.InvalidRequest, message, false),
            4 => new GenerationError(GenerationErrors.Timeout, message, true),
            8 => new GenerationError(GenerationErrors.RateLimited, message, true),
            10 or 13 or 14 => new GenerationError(GenerationErrors.ProviderError, message, true),
            _ => new GenerationError(GenerationErrors.ProviderError, message, false)
        };
    }
}
