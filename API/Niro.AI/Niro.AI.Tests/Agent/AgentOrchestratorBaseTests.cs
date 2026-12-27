using Moq;
using Niro.AI.Agent;
using Niro.AI.Tools;

namespace Niro.AI.Tests.Agent;

public class AgentOrchestratorBaseTests
{
    private const string Instructions = "You are a secret-instructions test agent.";

    public sealed class TimeArgs
    {
        public string Zone { get; set; } = "";
    }

    private sealed class TimeTools : IToolProvider
    {
        public string Name { get; } = $"orchestrator-time-{Guid.NewGuid():N}";
        public List<string> Received { get; } = [];

        [Tool("get_time", "Returns the time in a zone")]
        public string GetTime(TimeArgs args)
        {
            Received.Add(args.Zone);
            return $"12:00 {args.Zone}";
        }

        [Tool("explode", "Always throws")]
        public string Explode() => throw new InvalidOperationException("kaboom");

        public Task<List<Tool>> GetTools(CancellationToken ct = default) => Task.FromResult(this.CreateTools());
        public Task<ToolResponse> ExecuteToolAsync(ToolRequest toolRequest, CancellationToken ct = default) => this.InvokeToolAsync(toolRequest, ct);
    }

    private static ModelTurn ToolTurn(params ToolCall[] calls) => new() { ToolCalls = calls };

    private static ModelTurn Final(string text) => new() { Text = text };

    [Fact]
    public async Task ToolCallThenFinalText_ReturnsTextAndRecordsToolCalls()
    {
        var tools = new TimeTools();
        var orchestrator = new ScriptedOrchestrator(
            ToolTurn(new ToolCall("c1", "get_time", """{"zone":"UTC"}""")),
            Final("It is noon."));
        var context = orchestrator.CreateConversationContext(null);

        var result = await orchestrator.ExecuteAsync(context, tools, Instructions, "What time is it?");

        Assert.Equal("It is noon.", result.Result);
        Assert.Equal(["get_time"], result.ToolCalls);
        Assert.Equal(2, result.Iterations);
        Assert.False(result.MaxIterationsReached);
        Assert.Equal("fake", result.ProviderId);
        Assert.Equal(["UTC"], tools.Received);

        Assert.Equal(2, orchestrator.Calls.Count);
        Assert.Contains(orchestrator.Calls[0].Tools, t => t.Name == "get_time");
        var toolResult = orchestrator.Calls[1].History[^1];
        Assert.Equal(ChatRole.Tool, toolResult.Role);
        Assert.Equal("12:00 UTC", toolResult.Content);
    }

    [Fact]
    public async Task MultipleToolCallsInOneTurn_AreAllExecutedInOrder()
    {
        var tools = new TimeTools();
        var orchestrator = new ScriptedOrchestrator(
            ToolTurn(
                new ToolCall("a", "get_time", """{"zone":"UTC"}"""),
                new ToolCall("b", "get_time", """{"zone":"IST"}""")),
            ToolTurn(new ToolCall("c", "get_time", """{"zone":"PST"}""")),
            Final("done"));

        var result = await orchestrator.ExecuteAsync(new ConversationContext(), tools, Instructions, "times?");

        Assert.Equal(["get_time", "get_time", "get_time"], result.ToolCalls);
        Assert.Equal(["UTC", "IST", "PST"], tools.Received);
        Assert.Equal(3, result.Iterations);
    }

    [Fact]
    public async Task TokenUsage_IsSummedAcrossIterations()
    {
        var orchestrator = new ScriptedOrchestrator(
            new ModelTurn { ToolCalls = [new ToolCall("c1", "get_time", "{}")], InputTokens = 10, CachedInputTokens = 2, OutputTokens = 5 },
            new ModelTurn { Text = "ok", InputTokens = 20, CachedInputTokens = 4, OutputTokens = 7 });

        var result = await orchestrator.ExecuteAsync(new ConversationContext(), new TimeTools(), Instructions, "hi");

        Assert.Equal(30, result.InputTokenCount);
        Assert.Equal(6, result.InputCachedTokenCount);
        Assert.Equal(12, result.OutputTokenCount);
        Assert.Equal(42, result.TotalTokens);
    }

    [Fact]
    public async Task MaxIterations_ReturnsFallbackResultAndStoresIt()
    {
        var call = new ToolCall("c", "get_time", """{"zone":"UTC"}""");
        var orchestrator = new ScriptedOrchestrator(ToolTurn(call), ToolTurn(call), ToolTurn(call), ToolTurn(call));
        var context = new ConversationContext();

        var result = await orchestrator.ExecuteAsync(context, new TimeTools(), Instructions, "loop",
            new AgentRunOptions { MaxIterations = 3, FallbackResult = "gave up" });

        Assert.True(result.MaxIterationsReached);
        Assert.Equal("gave up", result.Result);
        Assert.Equal(3, result.Iterations);
        Assert.Equal(3, orchestrator.Calls.Count);
        Assert.Equal(3, result.ToolCalls.Count);

        var last = context.Messages[^1];
        Assert.Equal(ChatRole.Assistant, last.Role);
        Assert.Equal("gave up", last.Content);
    }

    [Fact]
    public async Task MaxIterationsBelowOne_StillCallsModelOnce()
    {
        var orchestrator = new ScriptedOrchestrator(Final("hello"));

        var result = await orchestrator.ExecuteAsync(new ConversationContext(), null, Instructions, "hi",
            new AgentRunOptions { MaxIterations = 0 });

        Assert.Equal("hello", result.Result);
        Assert.Equal(1, result.Iterations);
    }

    [Fact]
    public async Task ToolException_BecomesFailedToolResponse_AndLoopContinues()
    {
        var orchestrator = new ScriptedOrchestrator(
            ToolTurn(new ToolCall("c1", "explode", "{}")),
            Final("recovered"));
        var context = new ConversationContext();

        var result = await orchestrator.ExecuteAsync(context, new TimeTools(), Instructions, "go");

        Assert.Equal("recovered", result.Result);
        Assert.Equal(["explode"], result.ToolCalls);
        var toolMessage = context.Messages.Single(m => m.Role == ChatRole.Tool);
        Assert.Equal("Error: kaboom", toolMessage.Content);
        Assert.Equal("c1", toolMessage.ToolCallId);
    }

    [Fact]
    public async Task ToolReturningNull_BecomesFailedToolResponse()
    {
        var provider = new Mock<IToolProvider>();
        provider.SetupGet(p => p.Name).Returns($"orchestrator-null-{Guid.NewGuid():N}");
        provider.Setup(p => p.GetTools(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        provider.Setup(p => p.ExecuteToolAsync(It.IsAny<ToolRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ToolResponse)null!);
        var orchestrator = new ScriptedOrchestrator(ToolTurn(new ToolCall("c1", "x", "{}")), Final("ok"));
        var context = new ConversationContext();

        await orchestrator.ExecuteAsync(context, provider.Object, Instructions, "go");

        Assert.Equal("Tool returned no response.", context.Messages.Single(m => m.Role == ChatRole.Tool).Content);
    }

    [Fact]
    public async Task ToolCallWithoutProvider_ReturnsNotAvailable()
    {
        var orchestrator = new ScriptedOrchestrator(ToolTurn(new ToolCall("c1", "get_time", "{}")), Final("ok"));
        var context = new ConversationContext();

        var result = await orchestrator.ExecuteAsync(context, null, Instructions, "go");

        Assert.Equal("ok", result.Result);
        Assert.True(orchestrator.Calls[0].Tools.IsEmpty);
        Assert.Equal("Tool 'get_time' is not available.", context.Messages.Single(m => m.Role == ChatRole.Tool).Content);
    }

    [Fact]
    public async Task History_StoresAssistantToolCallBeforeToolResults()
    {
        var metadata = new Dictionary<string, string> { ["fake:sig"] = "abc" };
        var orchestrator = new ScriptedOrchestrator(
            new ModelTurn
            {
                Text = "Let me check.",
                Metadata = metadata,
                ToolCalls =
                [
                    new ToolCall("a", "get_time", """{"zone":"UTC"}"""),
                    new ToolCall("b", "get_time", """{"zone":"IST"}""")
                ]
            },
            Final("Done."));
        var context = new ConversationContext();
        context.AddUser("earlier");
        context.AddAssistant("earlier reply");

        await orchestrator.ExecuteAsync(context, new TimeTools(), Instructions, "now?");

        var roles = context.Messages.Select(m => m.Role).ToArray();
        Assert.Equal(
            [ChatRole.User, ChatRole.Assistant, ChatRole.User, ChatRole.Assistant, ChatRole.Tool, ChatRole.Tool, ChatRole.Assistant],
            roles);

        var assistant = context.Messages[3];
        Assert.Equal("Let me check.", assistant.Content);
        Assert.Equal(["a", "b"], assistant.ToolCalls!.Select(c => c.Id));
        Assert.Equal("abc", assistant.Metadata!["fake:sig"]);
        Assert.Equal("a", context.Messages[4].ToolCallId);
        Assert.Equal("get_time", context.Messages[4].ToolName);
        Assert.Equal("b", context.Messages[5].ToolCallId);
        Assert.Equal("Done.", context.Messages[6].Content);

        var firstCallHistory = orchestrator.Calls[0].History;
        Assert.Equal(3, firstCallHistory.Count);
        Assert.Equal("now?", firstCallHistory[^1].Content);
    }

    [Fact]
    public async Task MissingToolCallIdAndArguments_AreNormalized()
    {
        var tools = new Mock<IToolProvider>();
        tools.SetupGet(p => p.Name).Returns($"orchestrator-normalize-{Guid.NewGuid():N}");
        tools.Setup(p => p.GetTools(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        tools.Setup(p => p.ExecuteToolAsync(It.IsAny<ToolRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ToolResponse(true, "r"));
        var orchestrator = new ScriptedOrchestrator(ToolTurn(new ToolCall("", "t", "")), Final("ok"));
        var context = new ConversationContext();

        await orchestrator.ExecuteAsync(context, tools.Object, Instructions, "go");

        var call = context.Messages.Single(m => m.HasToolCalls).ToolCalls!.Single();
        Assert.StartsWith("call_", call.Id);
        Assert.Equal("{}", call.ArgumentsJson);
        Assert.Equal(call.Id, context.Messages.Single(m => m.Role == ChatRole.Tool).ToolCallId);
        tools.Verify(p => p.ExecuteToolAsync(new ToolRequest("t", "{}"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Instructions_ArePassedEveryCallButNeverPersisted()
    {
        var orchestrator = new ScriptedOrchestrator(
            ToolTurn(new ToolCall("c1", "get_time", """{"zone":"UTC"}""")),
            Final("ok"));
        var context = new ConversationContext();

        await orchestrator.ExecuteAsync(context, new TimeTools(), Instructions, "hi");

        Assert.All(orchestrator.Calls, c => Assert.Equal(Instructions, c.Instructions));
        Assert.DoesNotContain(context.Messages, m => m.Content == Instructions);
        Assert.DoesNotContain("secret-instructions", context.Save());
    }

    [Fact]
    public async Task NullInstructions_ArePassedAsEmptyString()
    {
        var orchestrator = new ScriptedOrchestrator(Final("ok"));

        await orchestrator.ExecuteAsync(new ConversationContext(), null, null!, "hi");

        Assert.Equal(string.Empty, orchestrator.Calls[0].Instructions);
    }

    [Fact]
    public async Task MaxHistoryMessages_TrimsBeforeFirstModelCall()
    {
        var context = new ConversationContext();
        for (var i = 0; i < 5; i++)
        {
            context.AddUser($"u{i}");
            context.AddAssistant($"a{i}");
        }
        var orchestrator = new ScriptedOrchestrator(Final("ok"));

        await orchestrator.ExecuteAsync(context, null, Instructions, "latest",
            new AgentRunOptions { MaxHistoryMessages = 3 });

        Assert.Equal(["u4", "a4", "latest"], orchestrator.Calls[0].History.Select(m => m.Content));
    }

    [Fact]
    public async Task ForeignContextImplementation_Throws()
    {
        var orchestrator = new ScriptedOrchestrator(Final("ok"));
        var foreign = new Mock<IConversationContext>().Object;

        await Assert.ThrowsAsync<ArgumentException>(
            () => orchestrator.ExecuteAsync(foreign, null, Instructions, "hi"));
    }

    [Fact]
    public async Task CancelledToken_Throws()
    {
        var orchestrator = new ScriptedOrchestrator(Final("ok"));
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => orchestrator.ExecuteAsync(new ConversationContext(), null, Instructions, "hi", ct: cts.Token));
    }

    [Fact]
    public async Task ContextRoundTrip_ContinuesConversationAcrossTurns()
    {
        var first = new ScriptedOrchestrator(Final("one"));
        var context = first.CreateConversationContext(null);
        await first.ExecuteAsync(context, null, Instructions, "q1");
        var saved = context.Save();

        var second = new ScriptedOrchestrator(Final("two"));
        var reloaded = second.CreateConversationContext(saved);
        await second.ExecuteAsync(reloaded, null, Instructions, "q2");

        Assert.Equal(["q1", "one", "q2"], second.Calls[0].History.Select(m => m.Content));
    }
}
