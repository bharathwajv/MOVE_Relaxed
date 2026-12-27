using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.DependencyInjection;
using Niro.AI.Dummy;
using Niro.AI.Agent;
using Niro.AI.Chat;
using Niro.AI.Embeddings;
using Niro.AI.Generation;
using Niro.AI.Tests.Integration;
using Niro.AI.Tools;

namespace Niro.AI.Tests.Dummy;

public class DummyProviderTests
{
    private static ServiceProvider Host() => ProviderTestHost.Build(
        (services, configuration) => services.AddDummyAI(configuration),
        new Dictionary<string, string?>
        {
            ["AI:DefaultChatProvider"] = ProviderIds.Dummy,
            ["AI:Dummy:StreamChunkDelayMs"] = "0"
        });

    [Fact]
    public void AddDummyAI_RegistersEveryContract_WithoutApiKey()
    {
        using var sp = Host();

        Assert.IsType<DummyAgentOrchestrator>(sp.GetRequiredKeyedService<IAgentOrchestrator>(ProviderIds.Dummy));
        Assert.IsType<DummyChatCompletion>(sp.GetRequiredKeyedService<IChatCompletion>(ProviderIds.Dummy));
        Assert.IsAssignableFrom<IStreamingChatCompletion>(sp.GetRequiredKeyedService<IChatCompletion>(ProviderIds.Dummy));
        Assert.IsType<DummyEmbedding>(sp.GetRequiredKeyedService<IEmbedding>(ProviderIds.Dummy));
        Assert.IsType<DummyGenerationProvider>(sp.GetRequiredKeyedService<IGenerationProvider>(ProviderIds.Dummy));
        Assert.Equal(ProviderIds.Dummy, sp.GetRequiredService<IAgentOrchestratorFactory>().Get().ProviderId);
    }

    [Fact]
    public async Task Chat_StreamMatchesComplete_AndJsonFollowsSchema()
    {
        using var sp = Host();
        var chat = sp.GetRequiredKeyedService<IChatCompletion>(ProviderIds.Dummy);
        var request = new ChatCompletionRequest { Prompt = "Hello from dummy", Instructions = "Be brief." };

        var completed = await chat.CompleteAsync(request);
        Assert.Contains("Hello from dummy", completed.Text);
        Assert.Contains("Be brief.", completed.Text);
        Assert.True(completed.OutputTokens > 0);

        var streamed = new List<string>();
        ChatCompletionResult? final = null;
        await foreach (var update in ((IStreamingChatCompletion)chat).StreamAsync(request))
        {
            if (!update.Done)
                streamed.Add(update.Delta);
            else
                final = update.Result;
        }

        Assert.Equal(completed.Text, string.Concat(streamed));
        Assert.Equal(completed.Text, final!.Text);

        var json = await chat.CompleteAsync(new ChatCompletionRequest
        {
            Prompt = "I want a refund",
            ResponseFormat = JsonResponseFormat.For<SampleClassification>()
        });
        var parsed = json.Deserialize<SampleClassification>();
        Assert.NotNull(parsed);
        Assert.Contains("I want a refund", json.Text);
        Assert.Equal(0.5, parsed.Confidence);
    }

    [Fact]
    public async Task Agent_CallsNamedTool_ThenAnswersWithResult()
    {
        using var sp = Host();
        var orchestrator = sp.GetRequiredKeyedService<IAgentOrchestrator>(ProviderIds.Dummy);
        var context = orchestrator.CreateConversationContext(null);

        var result = await orchestrator.ExecuteAsync(context, new EchoTools(), "demo", "Please Echo this phrase");

        Assert.Equal(["Echo"], result.ToolCalls);
        Assert.Contains("this phrase", result.Result);
        Assert.Contains("Echo", context.Save());
    }

    [Fact]
    public async Task Embeddings_AreDeterministic_AndOnePerInput()
    {
        using var sp = Host();
        var embeddings = sp.GetRequiredKeyedService<IEmbedding>(ProviderIds.Dummy);

        var first = await embeddings.GenerateEmbeddingAsync("refund policy");
        var second = await embeddings.GenerateEmbeddingAsync("refund policy");
        var batch = await embeddings.GenerateEmbeddingsAsync(["one", "two"], new EmbeddingOptions { Dimensions = 4 });

        Assert.Equal(first, second);
        Assert.Equal(4, batch[0].Length);
        Assert.Equal(2, batch.Count);
        Assert.False(batch[0].SequenceEqual(batch[1]));
    }

    [Fact]
    public async Task Generation_ImagesFinishImmediately_VideoCompletesOnPoll()
    {
        using var sp = Host();
        var images = sp.GetRequiredKeyedService<IGenerationProvider>(ProviderIds.Dummy);

        var image = await images.SubmitAsync(new GenerationRequest
        {
            Operation = GenerationOperation.TextToImage,
            Prompt = "a red square"
        });
        Assert.Equal(GenerationStatus.Succeeded, image.Status);
        Assert.Equal("image/png", image.Outputs![0].MimeType);
        Assert.Equal(0x89, image.Outputs[0].Bytes![0]);

        var edit = await images.SubmitAsync(new GenerationRequest
        {
            Operation = GenerationOperation.ImageEdit,
            Prompt = "change it",
            MaskFormat = MaskFormat.WhiteIsEdit,
            MaskImage = AssetRef.FromBytes([1, 2, 3], "image/png"),
            ReferenceImage = AssetRef.FromBytes([1, 2, 3], "image/png")
        });
        Assert.Equal(GenerationErrors.InvalidRequest, edit.Error!.Code);

        var video = await images.SubmitAsync(new GenerationRequest
        {
            Operation = GenerationOperation.TextToVideo,
            Prompt = "a short clip"
        });
        Assert.Equal(GenerationStatus.Processing, video.Status);

        var done = await images.CheckStatusAsync(video.ProviderJobId!);
        Assert.Equal(GenerationStatus.Succeeded, done.Status);
        Assert.Equal(video.JobId, done.JobId);
        Assert.Equal("video/mp4", done.Outputs![0].MimeType);
        Assert.NotNull(done.Outputs[0].Uri);
    }

    private sealed class SampleClassification
    {
        [Required] public string Category { get; set; } = "";
        [Required] public double Confidence { get; set; }
        public string Summary { get; set; } = "";
    }

    private sealed class EchoInput
    {
        public string Message { get; set; } = "";
    }

    private sealed class EchoTools : IToolProvider
    {
        public string Name => "dummy-test-echo";

        [Tool("Echo", "Echoes text.")]
        public string Echo(EchoInput input) => input.Message;

        public Task<List<Tool>> GetTools(CancellationToken ct = default) => Task.FromResult(this.CreateTools());

        public Task<ToolResponse> ExecuteToolAsync(ToolRequest toolRequest, CancellationToken ct = default) =>
            this.InvokeToolAsync(toolRequest, ct);
    }
}
