using System.Text.Json.Nodes;
using Google.GenAI;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Niro.AI.Agent;
using Niro.AI.Chat;
using Niro.AI.Gemini;
using Niro.AI.Generation;
using Niro.AI.OpenAI;
using OpenAI;

namespace Niro.AI.Tests.Generation;

public class ProviderCapabilityTests
{
    private static GeminiGenerationProvider Gemini(bool enterprise = false, string? videoModel = null)
    {
        var options = new GeminiProviderOptions { Enterprise = enterprise, ApiKey = "test-key", VideoModel = videoModel };
        options.ApplyDefaults();
        return new GeminiGenerationProvider(
            new Client(enterprise: enterprise, apiKey: options.ApiKey),
            Options.Create(options),
            NullLogger<GeminiGenerationProvider>.Instance);
    }

    [Theory]
    [InlineData(false, null, 1)]
    [InlineData(false, "veo-2.0-generate-001", 2)]
    [InlineData(true, null, 4)]
    public void Gemini_AdvertisesMaxVideosPerCall(bool enterprise, string? videoModel, int expected)
    {
        Assert.Equal(expected, Gemini(enterprise, videoModel).Capabilities.VideoOptions?.MaxVideosPerCall);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(0, null)]
    [InlineData(1, 1)]
    [InlineData(3, 2)]
    [InlineData(10, 2)]
    public void Gemini_ClampsVideoCount(int? count, int? expected)
    {
        Assert.Equal(expected, Gemini().VideoCount(count, "veo-2.0-generate-001"));
    }

    [Fact]
    public void Gemini_VideoCountFollowsRequestModel()
    {
        var provider = Gemini();

        Assert.Equal(1, provider.VideoCount(4, GeminiProviderOptions.DefaultVideoModel));
        Assert.Equal(2, provider.VideoCount(4, "veo-2.0-generate-001"));
    }

    [Fact]
    public void Gemini_AdvertisesEditAspectRatiosSeparately()
    {
        var image = Gemini().Capabilities.ImageOptions!;

        Assert.DoesNotContain("21:9", image.AspectRatios!);
        Assert.Contains("21:9", image.EditAspectRatios!);
    }

    [Theory]
    [InlineData(null, new[] { "1:1", "3:2", "2:3" })]
    [InlineData("dall-e-3", new[] { "1:1", "7:4", "4:7" })]
    [InlineData("dall-e-2", new[] { "1:1" })]
    public void OpenAI_AdvertisesOnlyExactRatiosForConfiguredModel(string? model, string[] expected)
    {
        var provider = new OpenAIGenerationProvider(
            Options.Create(new OpenAIProviderOptions { ApiKey = "sk-test", ImageModel = model }),
            new OpenAIClient("sk-test"),
            NullLogger<OpenAIGenerationProvider>.Instance);

        Assert.Equal(expected, provider.Capabilities.ImageOptions?.AspectRatios);
    }

    [Fact]
    public void GeminiChatHistory_DropsToolMessagesButKeepsText()
    {
        List<ChatMessage> history =
        [
            ChatMessage.User("weather?"),
            ChatMessage.AssistantToolCalls([new ToolCall("c1", "weather", "{}")], "checking"),
            ChatMessage.ToolResult("c1", "weather", "sunny"),
            ChatMessage.User("thanks")
        ];

        var contents = GeminiMapper.ToContents(history, includeToolMessages: false);
        var parts = contents.SelectMany(c => c.Parts!).ToList();

        Assert.All(parts, p => Assert.Null(p.FunctionCall));
        Assert.All(parts, p => Assert.Null(p.FunctionResponse));
        Assert.Equal(["weather?", "checking", "thanks"], parts.Select(p => p.Text));
    }

    [Fact]
    public void GeminiResponseSchema_AppliesDescriptionAndStrict()
    {
        var format = JsonResponseFormat.FromJson("r",
            """{"type":"object","properties":{"a":{"type":"string"},"b":{"type":"integer"}},"required":["a"]}""",
            description: "The answer", strict: true);

        var schema = (JsonObject)GeminiChatCompletion.ToResponseSchema(format);

        Assert.Equal("The answer", schema["description"]?.GetValue<string>());
        Assert.False(schema["additionalProperties"]?.GetValue<bool>());
        Assert.Equal(2, schema["required"]!.AsArray().Count);
        Assert.Null(format.Schema["description"]);
    }

    [Fact]
    public void GeminiResponseSchema_NonStrictKeepsSchemaAndExistingDescription()
    {
        var format = JsonResponseFormat.FromJson("r",
            """{"type":"object","description":"own","properties":{"a":{"type":"string"}}}""",
            description: "ignored", strict: false);

        var schema = (JsonObject)GeminiChatCompletion.ToResponseSchema(format);

        Assert.Equal("own", schema["description"]?.GetValue<string>());
        Assert.False(schema.ContainsKey("additionalProperties"));
    }
}
