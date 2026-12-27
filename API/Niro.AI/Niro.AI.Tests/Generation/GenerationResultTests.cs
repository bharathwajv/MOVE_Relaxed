using System.Text.Json;
using Niro.AI.Generation;

namespace Niro.AI.Tests.Generation;

public class GenerationResultTests
{
    private static readonly GenerationError Error = new(GenerationErrors.ProviderError, "boom", true);

    [Fact]
    public void JobId_IsStableAcrossSubmitAndStatusResultsOfOneProviderJob()
    {
        var submitted = GenerationResult.Processing("gemini", "operations/abc");
        var polled = GenerationResult.Processing("gemini", "operations/abc");
        var done = GenerationResult.Succeeded("gemini", [AssetRef.FromBytes([1], "video/mp4")]) with { ProviderJobId = "operations/abc" };
        var failed = GenerationResult.Failed("gemini", Error, "operations/abc");

        Assert.Equal(submitted.JobId, polled.JobId);
        Assert.Equal(submitted.JobId, done.JobId);
        Assert.Equal(submitted.JobId, failed.JobId);
        Assert.Equal(GenerationResult.JobIdFor("gemini", "operations/abc"), submitted.JobId);
        Assert.Matches("^[0-9a-f]{32}$", submitted.JobId);
    }

    [Fact]
    public void JobId_DiffersPerProviderAndProviderJob()
    {
        var id = GenerationResult.JobIdFor("gemini", "operations/abc");

        Assert.NotEqual(id, GenerationResult.JobIdFor("gemini", "operations/xyz"));
        Assert.NotEqual(id, GenerationResult.JobIdFor("dummy", "operations/abc"));
    }

    [Fact]
    public void JobId_WithoutProviderJobId_IsRandomButStablePerResult()
    {
        var a = GenerationResult.Succeeded("openai", []);
        var b = GenerationResult.Succeeded("openai", []);

        Assert.NotEqual(a.JobId, b.JobId);
        Assert.Equal(a.JobId, a.JobId);
        Assert.Equal(a.JobId, (a with { Outputs = [] }).JobId);
    }

    [Fact]
    public void JobId_ExplicitValueWins_AndRoundTripsThroughJson()
    {
        var result = GenerationResult.Processing("gemini", "operations/abc") with { JobId = "host-job-1" };

        var json = JsonSerializer.Serialize(result);
        var copy = JsonSerializer.Deserialize<GenerationResult>(json)!;

        Assert.Equal("host-job-1", result.JobId);
        Assert.Equal("host-job-1", copy.JobId);
    }
}
