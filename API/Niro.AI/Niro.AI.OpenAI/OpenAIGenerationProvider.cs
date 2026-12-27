using System.ClientModel;
using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Niro.AI.Generation;
using OpenAI;
using OpenAI.Images;

// gpt-image options (background, low/medium/high quality, 1536px sizes, output format) are marked experimental in OpenAI 2.x.
#pragma warning disable OPENAI001

namespace Niro.AI.OpenAI;

/// <summary>
/// Synchronous image provider on the OpenAI Images API (default <c>gpt-image-1</c>). <c>TextToImage</c> uses
/// <c>GenerateImages</c>; <c>ImageEdit</c> uses <c>GenerateImageEdits</c> with an optional mask (mask edit) or without
/// one (annotation edit: composite image + instruction). Masks must be <see cref="MaskFormat.TransparentIsEdit"/>. Outputs are bytes.
/// </summary>
/// <remarks>
/// <see cref="GenerationRequest.Extra"/> keys: <c>background</c> (<c>transparent</c>/<c>opaque</c>/<c>auto</c>),
/// <c>outputFormat</c> (<c>png</c>/<c>jpeg</c>/<c>webp</c>), <c>moderation</c> (<c>low</c>/<c>auto</c>),
/// <c>inputFidelity</c> (<c>high</c>/<c>low</c>, edits only). OpenAI has no negative prompt, so
/// <see cref="GenerationRequest.NegativePrompt"/> is appended to the prompt.
/// </remarks>
public sealed class OpenAIGenerationProvider(
    IOptions<OpenAIProviderOptions> options,
    [FromKeyedServices(ProviderIds.OpenAI)] OpenAIClient client,
    ILogger<OpenAIGenerationProvider> logger) : IGenerationProvider
{
    public const string BackgroundKey = "background";
    public const string OutputFormatKey = "outputFormat";
    public const string ModerationKey = "moderation";
    public const string InputFidelityKey = "inputFidelity";

    private const int MaxImages = 10;

    private readonly OpenAIProviderOptions _options = options.Value;
    private readonly ConcurrentDictionary<string, ImageClient> _imageClients = new(StringComparer.Ordinal);

    /// <summary>
    /// <see cref="ImageOptions.AspectRatios"/> lists the ratios the configured model produces exactly (gpt-image:
    /// 1:1, 3:2, 2:3; dall-e-3: 1:1, 7:4, 4:7; dall-e-2: 1:1). Other requested ratios map to the nearest of those
    /// (wider than 1.2 → landscape, taller than 1/1.2 → portrait, otherwise square).
    /// </summary>
    public ProviderCapabilities Capabilities { get; } = new()
    {
        ProviderId = ProviderIds.OpenAI,
        Modalities = [GenerationModality.Image],
        Operations = new ProviderOperations { TextToImage = true, ImageEdit = true },
        ImageOptions = new ImageOptions
        {
            AspectRatios = ExactAspectRatios(options.Value.ImageModel ?? OpenAIProviderOptions.DefaultImageModel),
            QualityTiers = ["low", "medium", "high", "auto"],
            TransparentBackground = true,
            MaxImagesPerCall = MaxImages,
            AnnotationEdit = true,
            MaskEdit = true,
            MaskFormat = MaskFormat.TransparentIsEdit
        },
        CostModel = new CostModel { Unit = CostUnit.PerImage, MarkupPct = 0 }
    };

    public async Task<GenerationResult> SubmitAsync(GenerationRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!Capabilities.Supports(request.Operation))
            return GenerationResult.Failed(ProviderIds.OpenAI, GenerationErrors.UnsupportedOperation(ProviderIds.OpenAI, request.Operation));
        if (GenerationErrors.MaskFormatMismatch(Capabilities, request) is { } maskError)
            return GenerationResult.Failed(ProviderIds.OpenAI, maskError);

        var model = request.Model ?? _options.ImageModel ?? OpenAIProviderOptions.DefaultImageModel;
        try
        {
            var images = request.Operation == GenerationOperation.ImageEdit
                ? await EditAsync(model, request, ct).ConfigureAwait(false)
                : await GenerateAsync(model, request, ct).ConfigureAwait(false);
            if (images is null)
                return GenerationResult.Failed(ProviderIds.OpenAI, new GenerationError(GenerationErrors.InvalidRequest,
                    "OpenAI image edit requires ReferenceImage.Bytes (and MaskImage.Bytes when a mask is given).", false));

            var mimeType = ToMimeType(images.OutputFileFormat ?? ParseFileFormat(request));
            var outputs = images
                .Select(i => i.ImageBytes is { } bytes
                    ? AssetRef.FromBytes(bytes.ToArray(), mimeType)
                    : i.ImageUri is { } uri ? AssetRef.FromUri(uri, mimeType) : null)
                .OfType<AssetRef>()
                .ToList();

            return outputs.Count > 0
                ? GenerationResult.Succeeded(ProviderIds.OpenAI, outputs, images)
                : GenerationResult.Failed(ProviderIds.OpenAI,
                    new GenerationError(GenerationErrors.ProviderError, "OpenAI returned no images.", true), raw: images);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (ClientResultException ex)
        {
            logger.LogWarning(ex, "Niro.AI OpenAI {Operation} failed with status {Status}", request.Operation, ex.Status);
            return GenerationResult.Failed(ProviderIds.OpenAI, ToError(ex));
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Niro.AI OpenAI {Operation} failed", request.Operation);
            return GenerationResult.Failed(ProviderIds.OpenAI, GenerationErrors.FromException(ex));
        }
    }

    public Task<GenerationResult> CheckStatusAsync(string providerJobId, CancellationToken ct = default) =>
        Task.FromResult(GenerationResult.Failed(ProviderIds.OpenAI,
            new GenerationError(GenerationErrors.Unsupported,
                "OpenAI image generation is synchronous; results are returned by SubmitAsync.", false),
            providerJobId));

    private async Task<GeneratedImageCollection> GenerateAsync(string model, GenerationRequest request, CancellationToken ct)
    {
        var sdkOptions = new ImageGenerationOptions
        {
            Size = ToSize(model, request.AspectRatio),
            Quality = ToQuality(request.Quality),
            Background = ParseBackground(request),
            OutputFileFormat = ParseFileFormat(request)
        };
        if (GetExtra(request, ModerationKey) is { } moderation) sdkOptions.ModerationLevel = new GeneratedImageModerationLevel(moderation);
        if (IsDallE(model)) sdkOptions.ResponseFormat = GeneratedImageFormat.Bytes;
        if (request.Metadata?.UserId is { } userId) sdkOptions.EndUserId = userId;

        var result = await GetClient(model)
            .GenerateImagesAsync(BuildPrompt(request), ToCount(model, request.Count), sdkOptions, ct)
            .ConfigureAwait(false);
        return result.Value;
    }

    private async Task<GeneratedImageCollection?> EditAsync(string model, GenerationRequest request, CancellationToken ct)
    {
        if (request.ReferenceImage?.Bytes is not { } imageBytes) return null;
        if (request.MaskImage is not null && request.MaskImage.Bytes is null) return null;

        var sdkOptions = new ImageEditOptions
        {
            Size = ToSize(model, request.AspectRatio),
            Quality = ToQuality(request.Quality),
            Background = ParseBackground(request),
            OutputFileFormat = ParseFileFormat(request)
        };
        if (GetExtra(request, InputFidelityKey) is { } fidelity) sdkOptions.InputFidelity = new ImageInputFidelity(fidelity);
        if (IsDallE(model)) sdkOptions.ResponseFormat = GeneratedImageFormat.Bytes;
        if (request.Metadata?.UserId is { } userId) sdkOptions.EndUserId = userId;

        var imageClient = GetClient(model);
        var prompt = BuildPrompt(request);
        var count = ToCount(model, request.Count);
        using var image = new MemoryStream(imageBytes, writable: false);

        ClientResult<GeneratedImageCollection> result;
        if (request.MaskImage?.Bytes is { } maskBytes)
        {
            using var mask = new MemoryStream(maskBytes, writable: false);
            result = await imageClient.GenerateImageEditsAsync(
                    image, FileName("image", request.ReferenceImage.MimeType), prompt,
                    mask, FileName("mask", request.MaskImage.MimeType), count, sdkOptions, ct)
                .ConfigureAwait(false);
        }
        else
        {
            result = await imageClient.GenerateImageEditsAsync(
                    image, FileName("image", request.ReferenceImage.MimeType), prompt, count, sdkOptions, ct)
                .ConfigureAwait(false);
        }

        return result.Value;
    }

    private ImageClient GetClient(string model) => _imageClients.GetOrAdd(model, client.GetImageClient);

    private static string BuildPrompt(GenerationRequest request) =>
        string.IsNullOrWhiteSpace(request.NegativePrompt)
            ? request.Prompt
            : $"{request.Prompt}\n\nAvoid: {request.NegativePrompt}";

    private static bool IsDallE(string model) => model.StartsWith("dall-e", StringComparison.OrdinalIgnoreCase);

    private static int ToCount(string model, int? count) =>
        model.StartsWith("dall-e-3", StringComparison.OrdinalIgnoreCase) ? 1 : Math.Clamp(count ?? 1, 1, MaxImages);

    /// <summary>Ratios of the sizes <see cref="ToSize"/> can return for <paramref name="model"/>.</summary>
    internal static IReadOnlyList<string> ExactAspectRatios(string model) =>
        model.StartsWith("dall-e-2", StringComparison.OrdinalIgnoreCase) ? ["1:1"]
        : model.StartsWith("dall-e-3", StringComparison.OrdinalIgnoreCase) ? ["1:1", "7:4", "4:7"]
        : ["1:1", "3:2", "2:3"];

    /// <summary>Maps an aspect ratio to the nearest size the model supports; null lets the API choose.</summary>
    private static GeneratedImageSize? ToSize(string model, string? aspectRatio)
    {
        if (ParseRatio(aspectRatio) is not { } ratio) return null;

        if (model.StartsWith("dall-e-2", StringComparison.OrdinalIgnoreCase)) return GeneratedImageSize.W1024xH1024;
        if (model.StartsWith("dall-e-3", StringComparison.OrdinalIgnoreCase))
            return ratio switch
            {
                > 1.2 => GeneratedImageSize.W1792xH1024,
                < 1 / 1.2 => GeneratedImageSize.W1024xH1792,
                _ => GeneratedImageSize.W1024xH1024
            };

        return ratio switch
        {
            > 1.2 => GeneratedImageSize.W1536xH1024,
            < 1 / 1.2 => GeneratedImageSize.W1024xH1536,
            _ => GeneratedImageSize.W1024xH1024
        };
    }

    private static double? ParseRatio(string? aspectRatio)
    {
        if (string.IsNullOrWhiteSpace(aspectRatio)) return null;
        var parts = aspectRatio.Split(':', 'x', 'X');
        return parts.Length == 2
               && double.TryParse(parts[0], System.Globalization.CultureInfo.InvariantCulture, out var w)
               && double.TryParse(parts[1], System.Globalization.CultureInfo.InvariantCulture, out var h)
               && w > 0 && h > 0
            ? w / h
            : null;
    }

    private static GeneratedImageQuality? ToQuality(string? quality) => quality?.Trim().ToLowerInvariant() switch
    {
        "low" => GeneratedImageQuality.LowQuality,
        "medium" => GeneratedImageQuality.MediumQuality,
        "high" => GeneratedImageQuality.HighQuality,
        "auto" => GeneratedImageQuality.Auto,
        "standard" => GeneratedImageQuality.Standard,
        "hd" => GeneratedImageQuality.High,
        _ => null
    };

    private static GeneratedImageBackground? ParseBackground(GenerationRequest request) =>
        GetExtra(request, BackgroundKey)?.ToLowerInvariant() switch
        {
            "transparent" => GeneratedImageBackground.Transparent,
            "opaque" => GeneratedImageBackground.Opaque,
            "auto" => GeneratedImageBackground.Auto,
            _ => null
        };

    private static GeneratedImageFileFormat? ParseFileFormat(GenerationRequest request) =>
        GetExtra(request, OutputFormatKey)?.ToLowerInvariant() switch
        {
            "png" => GeneratedImageFileFormat.Png,
            "jpeg" or "jpg" => GeneratedImageFileFormat.Jpeg,
            "webp" => GeneratedImageFileFormat.Webp,
            _ => null
        };

    private static string ToMimeType(GeneratedImageFileFormat? format) =>
        format == GeneratedImageFileFormat.Jpeg ? "image/jpeg"
        : format == GeneratedImageFileFormat.Webp ? "image/webp"
        : "image/png";

    /// <summary>The SDK infers the multipart content type from the file extension.</summary>
    private static string FileName(string name, string? mimeType) => mimeType?.ToLowerInvariant() switch
    {
        "image/jpeg" or "image/jpg" => $"{name}.jpg",
        "image/webp" => $"{name}.webp",
        _ => $"{name}.png"
    };

    private static string? GetExtra(GenerationRequest request, string key) => request.Extra.GetExtra(key);

    /// <summary>Status drives retryability; OpenAI moderation error codes map to <see cref="GenerationErrors.ContentBlocked"/>.</summary>
    private static GenerationError ToError(ClientResultException ex)
    {
        var code = TryReadErrorCode(ex);
        if (code is not null && (code.Contains("moderation", StringComparison.OrdinalIgnoreCase)
                                 || code.Contains("content_policy", StringComparison.OrdinalIgnoreCase)
                                 || code.Contains("safety", StringComparison.OrdinalIgnoreCase)))
            return new GenerationError(GenerationErrors.ContentBlocked, ex.Message, false);

        if (ex.Status == 0 && ex.InnerException is { } inner) return GenerationErrors.FromException(inner);
        return GenerationErrors.FromException(ex, ex.Status == 0 ? null : ex.Status);
    }

    private static string? TryReadErrorCode(ClientResultException ex)
    {
        try
        {
            if (ex.GetRawResponse()?.Content is not { } content) return null;
            using var doc = JsonDocument.Parse(content.ToMemory());
            return doc.RootElement.TryGetProperty("error", out var error)
                   && error.TryGetProperty("code", out var code)
                   && code.ValueKind == JsonValueKind.String
                ? code.GetString()
                : null;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
