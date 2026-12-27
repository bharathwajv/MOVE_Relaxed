using System.Text.Json.Serialization;

namespace Niro.AI.Generation;

[JsonConverter(typeof(JsonStringEnumConverter<GenerationModality>))]
public enum GenerationModality
{
    Image,
    Video
}

[JsonConverter(typeof(JsonStringEnumConverter<GenerationOperation>))]
public enum GenerationOperation
{
    TextToImage,

    /// <summary>Edit of <c>ReferenceImage</c>: mask inpainting (<c>MaskImage</c> set) or annotation edit (composite + instruction).</summary>
    ImageEdit,

    ImageToImage,
    TextToVideo,
    ImageToVideo
}

/// <summary>How an inpainting mask marks the area to edit. The library has no image codec, so masks are never converted.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<MaskFormat>))]
public enum MaskFormat
{
    /// <summary>PNG with an alpha channel; fully transparent pixels are edited (OpenAI convention).</summary>
    TransparentIsEdit,

    /// <summary>Black-and-white image; white pixels are edited, black are kept (Imagen convention).</summary>
    WhiteIsEdit
}

[JsonConverter(typeof(JsonStringEnumConverter<CostUnit>))]
public enum CostUnit
{
    PerImage,
    PerSecond,
    PerCall
}

/// <summary>
/// What a generation provider supports, declared per provider (not per request).
/// A null/false member means "unsupported"; never assume defaults.
/// </summary>
public sealed record ProviderCapabilities
{
    public required string ProviderId { get; init; }
    public IReadOnlyList<GenerationModality> Modalities { get; init; } = [];
    public ProviderOperations Operations { get; init; } = new();
    public ImageOptions? ImageOptions { get; init; }
    public VideoOptions? VideoOptions { get; init; }
    public required CostModel CostModel { get; init; }

    public bool Supports(GenerationOperation operation) => Operations.Supports(operation);
}

public sealed record ProviderOperations
{
    public bool? TextToImage { get; init; }
    public bool? ImageEdit { get; init; }
    public bool? ImageToImage { get; init; }
    public bool? TextToVideo { get; init; }
    public bool? ImageToVideo { get; init; }

    public bool Supports(GenerationOperation operation) => operation switch
    {
        GenerationOperation.TextToImage => TextToImage == true,
        GenerationOperation.ImageEdit => ImageEdit == true,
        GenerationOperation.ImageToImage => ImageToImage == true,
        GenerationOperation.TextToVideo => TextToVideo == true,
        GenerationOperation.ImageToVideo => ImageToVideo == true,
        _ => false
    };
}

public sealed record ImageOptions
{
    /// <summary>
    /// Ratios the provider produces exactly for <see cref="GenerationOperation.TextToImage"/> with the configured model.
    /// Other <see cref="GenerationRequest.AspectRatio"/> values are accepted and mapped to the nearest listed ratio.
    /// </summary>
    public IReadOnlyList<string>? AspectRatios { get; init; }

    /// <summary>
    /// Ratios for <see cref="GenerationOperation.ImageEdit"/> / <see cref="GenerationOperation.ImageToImage"/> when they
    /// differ from <see cref="AspectRatios"/> (e.g. a different edit model); null means the same as <see cref="AspectRatios"/>.
    /// </summary>
    public IReadOnlyList<string>? EditAspectRatios { get; init; }

    public IReadOnlyList<string>? QualityTiers { get; init; }
    public bool? TransparentBackground { get; init; }
    public int? MaxImagesPerCall { get; init; }

    /// <summary>Circle/highlight-based visual edit (composite image + instruction).</summary>
    public bool? AnnotationEdit { get; init; }

    /// <summary>Literal mask inpainting (<see cref="GenerationRequest.MaskImage"/>).</summary>
    public bool? MaskEdit { get; init; }

    /// <summary>
    /// Mask format the provider expects when <see cref="MaskEdit"/> is true. Requests whose
    /// <see cref="GenerationRequest.MaskFormat"/> differs fail with <see cref="GenerationErrors.InvalidRequest"/>.
    /// </summary>
    public MaskFormat? MaskFormat { get; init; }
}

public sealed record VideoOptions
{
    public int? MaxDurationSec { get; init; }
    public IReadOnlyList<string>? AspectRatios { get; init; }
    public IReadOnlyList<string>? Resolutions { get; init; }

    /// <summary>Most videos one request can return; larger <see cref="GenerationRequest.Count"/> values are clamped to it.</summary>
    public int? MaxVideosPerCall { get; init; }
}

/// <summary>Internal cost accounting. <see cref="MarkupPct"/> is 0 for direct providers.</summary>
public sealed record CostModel
{
    public required CostUnit Unit { get; init; }
    public decimal MarkupPct { get; init; }
}
