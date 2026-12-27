using System.Net;
using Niro.AI.Generation;

namespace Niro.AI.Tests.Generation;

public class GenerationErrorsTests
{
    [Theory]
    [InlineData(429, GenerationErrors.RateLimited, true)]
    [InlineData(500, GenerationErrors.ProviderError, true)]
    [InlineData(503, GenerationErrors.ProviderError, true)]
    [InlineData(400, GenerationErrors.InvalidRequest, false)]
    [InlineData(401, GenerationErrors.InvalidRequest, false)]
    [InlineData(404, GenerationErrors.InvalidRequest, false)]
    [InlineData(302, GenerationErrors.Unknown, false)]
    public void FromStatus_MapsCodeAndRetryable(int status, string code, bool retryable)
    {
        var error = GenerationErrors.FromStatus(status, "msg");

        Assert.Equal(new GenerationError(code, "msg", retryable), error);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    public void FromStatus_NoStatus_IsUnknownAndNotRetryable(int? status)
    {
        Assert.Equal(new GenerationError(GenerationErrors.Unknown, "msg", false), GenerationErrors.FromStatus(status, "msg"));
    }

    [Fact]
    public void FromStatus_ExplicitCodeWins_ButRetryableStillFromStatus()
    {
        var error = GenerationErrors.FromStatus(503, "msg", GenerationErrors.ContentBlocked);
        Assert.Equal(new GenerationError(GenerationErrors.ContentBlocked, "msg", true), error);
    }

    [Theory]
    [InlineData(429, true)]
    [InlineData(500, true)]
    [InlineData(599, true)]
    [InlineData(400, false)]
    [InlineData(200, false)]
    public void IsRetryableStatus(int status, bool expected)
    {
        Assert.Equal(expected, GenerationErrors.IsRetryableStatus(status));
    }

    public static TheoryData<Exception, string, bool> ExceptionCases => new()
    {
        { new HttpRequestException("rate", null, HttpStatusCode.TooManyRequests), GenerationErrors.RateLimited, true },
        { new HttpRequestException("bad", null, HttpStatusCode.BadRequest), GenerationErrors.InvalidRequest, false },
        { new HttpRequestException("gateway", null, HttpStatusCode.BadGateway), GenerationErrors.ProviderError, true },
        { new HttpRequestException("network down"), GenerationErrors.ProviderError, true },
        { new TimeoutException("slow"), GenerationErrors.Timeout, true },
        { new TaskCanceledException("timed out"), GenerationErrors.Timeout, true },
        { new NotSupportedException("nope"), GenerationErrors.Unsupported, false },
        { new ArgumentException("bad arg"), GenerationErrors.InvalidRequest, false },
        { new InvalidOperationException("weird"), GenerationErrors.Unknown, false }
    };

    [Theory]
    [MemberData(nameof(ExceptionCases))]
    public void FromException_MapsCodeAndRetryable(Exception ex, string code, bool retryable)
    {
        var error = GenerationErrors.FromException(ex);

        Assert.Equal(code, error.Code);
        Assert.Equal(retryable, error.Retryable);
        Assert.Equal(ex.Message, error.Message);
    }

    [Fact]
    public void FromException_ExplicitStatusCodeOverridesExceptionType()
    {
        var error = GenerationErrors.FromException(new InvalidOperationException("sdk"), 429);
        Assert.Equal(new GenerationError(GenerationErrors.RateLimited, "sdk", true), error);
    }

    [Fact]
    public void UnsupportedOperation_IsNotRetryable()
    {
        var error = GenerationErrors.UnsupportedOperation("openai", GenerationOperation.TextToVideo);

        Assert.Equal(GenerationErrors.Unsupported, error.Code);
        Assert.False(error.Retryable);
        Assert.Contains("TextToVideo", error.Message);
    }
}
