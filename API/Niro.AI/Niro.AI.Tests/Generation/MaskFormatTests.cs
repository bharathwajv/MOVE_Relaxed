using Google.GenAI;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Niro.AI.Gemini;
using Niro.AI.Generation;
using Niro.AI.OpenAI;
using OpenAI;

namespace Niro.AI.Tests.Generation;

public class MaskFormatTests
{
    private static readonly AssetRef Png = AssetRef.FromBytes([1, 2, 3], "image/png");

    private static ProviderCapabilities Capabilities(MaskFormat? format) => new()
    {
        ProviderId = "test",
        Operations = new ProviderOperations { ImageEdit = true },
        ImageOptions = new ImageOptions { MaskEdit = true, MaskFormat = format },
        CostModel = new CostModel { Unit = CostUnit.PerImage }
    };

    private static GenerationRequest MaskEdit(MaskFormat? format = null) => new()
    {
        Operation = GenerationOperation.ImageEdit,
        Prompt = "replace the sky",
        ReferenceImage = Png,
        MaskImage = Png,
        MaskFormat = format ?? MaskFormat.TransparentIsEdit
    };

    [Fact]
    public void Request_DefaultsToTransparentIsEdit()
    {
        Assert.Equal(MaskFormat.TransparentIsEdit, new GenerationRequest { Operation = GenerationOperation.ImageEdit, Prompt = "p" }.MaskFormat);
    }

    [Theory]
    [InlineData(MaskFormat.TransparentIsEdit)]
    [InlineData(MaskFormat.WhiteIsEdit)]
    public void Mismatch_NullWhenFormatsMatch(MaskFormat format)
    {
        Assert.Null(GenerationErrors.MaskFormatMismatch(Capabilities(format), MaskEdit(format)));
    }

    [Fact]
    public void Mismatch_NullWithoutMaskOrDeclaredFormat()
    {
        Assert.Null(GenerationErrors.MaskFormatMismatch(Capabilities(MaskFormat.WhiteIsEdit), MaskEdit() with { MaskImage = null }));
        Assert.Null(GenerationErrors.MaskFormatMismatch(Capabilities(null), MaskEdit(MaskFormat.WhiteIsEdit)));
    }

    [Fact]
    public void Mismatch_ReturnsNonRetryableInvalidRequest()
    {
        var error = GenerationErrors.MaskFormatMismatch(Capabilities(MaskFormat.WhiteIsEdit), MaskEdit(MaskFormat.TransparentIsEdit));

        Assert.NotNull(error);
        Assert.Equal(GenerationErrors.InvalidRequest, error.Code);
        Assert.False(error.Retryable);
        Assert.Contains(nameof(MaskFormat.WhiteIsEdit), error.Message);
        Assert.Contains(nameof(MaskFormat.TransparentIsEdit), error.Message);
    }

    [Fact]
    public async Task OpenAI_DeclaresTransparentIsEdit_AndRejectsWhiteMaskWithoutCallingApi()
    {
        var provider = new OpenAIGenerationProvider(
            Options.Create(new OpenAIProviderOptions { ApiKey = "sk-test" }),
            new OpenAIClient("sk-test"),
            NullLogger<OpenAIGenerationProvider>.Instance);

        Assert.Equal(MaskFormat.TransparentIsEdit, provider.Capabilities.ImageOptions?.MaskFormat);

        var result = await provider.SubmitAsync(MaskEdit(MaskFormat.WhiteIsEdit));

        Assert.Equal(GenerationStatus.Failed, result.Status);
        Assert.Equal(GenerationErrors.InvalidRequest, result.Error?.Code);
    }

    [Fact]
    public async Task GeminiEnterprise_DeclaresWhiteIsEdit_AndRejectsTransparentMaskWithoutCallingApi()
    {
        var options = new GeminiProviderOptions { Enterprise = true, ApiKey = "test-key" };
        options.ApplyDefaults();
        var provider = new GeminiGenerationProvider(
            new Client(enterprise: true, apiKey: options.ApiKey),
            Options.Create(options),
            NullLogger<GeminiGenerationProvider>.Instance);

        Assert.Equal(MaskFormat.WhiteIsEdit, provider.Capabilities.ImageOptions?.MaskFormat);

        var result = await provider.SubmitAsync(MaskEdit(MaskFormat.TransparentIsEdit));

        Assert.Equal(GenerationStatus.Failed, result.Status);
        Assert.Equal(GenerationErrors.InvalidRequest, result.Error?.Code);
    }

    [Theory]
    [InlineData(GenerationOperation.ImageToImage)]
    [InlineData(GenerationOperation.ImageToVideo)]
    public async Task BothProviders_CheckMaskFormatBeforeRouting(GenerationOperation operation)
    {
        var options = new GeminiProviderOptions { Enterprise = true, ApiKey = "test-key" };
        options.ApplyDefaults();
        var gemini = new GeminiGenerationProvider(
            new Client(enterprise: true, apiKey: options.ApiKey),
            Options.Create(options),
            NullLogger<GeminiGenerationProvider>.Instance);

        var result = await gemini.SubmitAsync(MaskEdit(MaskFormat.TransparentIsEdit) with { Operation = operation });

        Assert.Equal(GenerationErrors.InvalidRequest, result.Error?.Code);
        Assert.Contains(nameof(MaskFormat.WhiteIsEdit), result.Error?.Message);
    }

    [Fact]
    public async Task GeminiDeveloperApi_HasNoMaskEdit()
    {
        var options = new GeminiProviderOptions { ApiKey = "test-key" };
        options.ApplyDefaults();
        var provider = new GeminiGenerationProvider(
            new Client(apiKey: options.ApiKey),
            Options.Create(options),
            NullLogger<GeminiGenerationProvider>.Instance);

        Assert.NotEqual(true, provider.Capabilities.ImageOptions?.MaskEdit);
        Assert.Null(provider.Capabilities.ImageOptions?.MaskFormat);

        var result = await provider.SubmitAsync(MaskEdit(MaskFormat.WhiteIsEdit));

        Assert.Equal(GenerationStatus.Failed, result.Status);
        Assert.Equal(GenerationErrors.Unsupported, result.Error?.Code);
    }
}
