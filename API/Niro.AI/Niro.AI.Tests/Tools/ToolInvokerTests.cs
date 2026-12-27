using System.Text.Json;
using Niro.AI.Tools;

namespace Niro.AI.Tests.Tools;

public class ToolInvokerTests
{
    public enum Unit { Celsius, Fahrenheit }

    public sealed class WeatherArgs
    {
        public string City { get; set; } = "";
        public int Days { get; set; }
        public Unit Unit { get; set; }
    }

    public sealed record Forecast(string City, int Days, string Unit);

    private sealed class WeatherTools : IToolProvider
    {
        public string Name => "invoker-weather-tools";
        public CancellationToken LastToken { get; private set; }
        public bool VoidCalled { get; private set; }

        [Tool("get_weather", "Weather forecast")]
        public ToolResponse GetWeather(WeatherArgs args) => new(true, $"{args.City}|{args.Days}|{args.Unit}");

        [Tool("get_forecast", "Forecast object")]
        public Task<Forecast> GetForecastAsync(WeatherArgs args, CancellationToken ct)
        {
            LastToken = ct;
            return Task.FromResult(new Forecast(args.City, args.Days, args.Unit.ToString()));
        }

        [Tool("get_time", "Current time")]
        public string GetTime() => "12:00";

        [Tool("value_task", "ValueTask result")]
        public ValueTask<ToolResponse> ValueTaskTool() => ValueTask.FromResult(new ToolResponse(true, "vt"));

        [Tool("void_task", "Async no result")]
        public async Task VoidTaskAsync()
        {
            await Task.Yield();
            VoidCalled = true;
        }

        [Tool("explode", "Throws")]
        public string Explode() => throw new InvalidOperationException("boom");

        public Task<List<Tool>> GetTools(CancellationToken ct = default) => Task.FromResult(this.CreateTools());
        public Task<ToolResponse> ExecuteToolAsync(ToolRequest toolRequest, CancellationToken ct = default) => this.InvokeToolAsync(toolRequest, ct);
    }

    private readonly WeatherTools _tools = new();

    [Fact]
    public async Task ValidCall_DeserializesArgumentsCaseInsensitively()
    {
        var response = await _tools.InvokeToolAsync(
            new ToolRequest("get_weather", """{"CITY":"Paris","days":"3","unit":"Fahrenheit"}"""));

        Assert.True(response.Success);
        Assert.Equal("Paris|3|Fahrenheit", response.Data);
    }

    [Fact]
    public async Task ToolNameLookup_IsCaseInsensitive()
    {
        var response = await _tools.InvokeToolAsync(new ToolRequest("GET_TIME", ""));
        Assert.Equal(new ToolResponse(true, "12:00"), response);
    }

    [Fact]
    public async Task ObjectResult_IsSerializedAsJson_AndCancellationTokenIsPassed()
    {
        using var cts = new CancellationTokenSource();
        var response = await _tools.InvokeToolAsync(
            new ToolRequest("get_forecast", """{"city":"Oslo","days":2}"""), cts.Token);

        Assert.True(response.Success);
        using var doc = JsonDocument.Parse(response.Data);
        Assert.Equal("Oslo", doc.RootElement.GetProperty("city").GetString());
        Assert.Equal(2, doc.RootElement.GetProperty("days").GetInt32());
        Assert.Equal(cts.Token, _tools.LastToken);
    }

    [Fact]
    public async Task ValueTaskOfToolResponse_IsUnwrapped()
    {
        var response = await _tools.InvokeToolAsync(new ToolRequest("value_task", "{}"));
        Assert.Equal(new ToolResponse(true, "vt"), response);
    }

    [Fact]
    public async Task NonGenericTask_ReturnsEmptySuccess()
    {
        var response = await _tools.InvokeToolAsync(new ToolRequest("void_task", "{}"));

        Assert.Equal(new ToolResponse(true, string.Empty), response);
        Assert.True(_tools.VoidCalled);
    }

    [Fact]
    public async Task UnknownTool_ReturnsFailure()
    {
        var response = await _tools.InvokeToolAsync(new ToolRequest("nope", "{}"));

        Assert.False(response.Success);
        Assert.Contains("Unknown tool 'nope'", response.Data);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{"city":"Paris","days":"many"}""")]
    [InlineData("""{"city":""")]
    public async Task BadJson_ReturnsFailure(string json)
    {
        var response = await _tools.InvokeToolAsync(new ToolRequest("get_weather", json));

        Assert.False(response.Success);
        Assert.Contains("Invalid arguments for tool 'get_weather'", response.Data);
    }

    [Fact]
    public async Task NullJson_ReturnsArgumentsRequired()
    {
        var response = await _tools.InvokeToolAsync(new ToolRequest("get_weather", "null"));

        Assert.False(response.Success);
        Assert.Contains("Arguments are required", response.Data);
    }

    [Fact]
    public async Task EmptyArguments_AreTreatedAsEmptyObject()
    {
        var response = await _tools.InvokeToolAsync(new ToolRequest("get_weather", "  "));
        Assert.Equal(new ToolResponse(true, "|0|Celsius"), response);
    }

    [Fact]
    public async Task ToolException_Propagates()
    {
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _tools.InvokeToolAsync(new ToolRequest("explode", "{}")));
        Assert.Equal("boom", ex.Message);
    }
}
