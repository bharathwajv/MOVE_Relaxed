using System.Text.Json;
using Niro.AI.Agent;

namespace Niro.AI.Tests.Agent;

public class ConversationContextTests
{
    private static ConversationContext SampleConversation()
    {
        var context = new ConversationContext();
        context.AddUser("What time is it?");
        var call = new ToolCall("c1", "get_time", """{"zone":"UTC"}""")
        {
            Metadata = new Dictionary<string, string> { ["gemini:thoughtSignature"] = "sig" }
        };
        context.Add(new ChatMessage
        {
            Role = ChatRole.Assistant,
            ToolCalls = [call],
            Metadata = new Dictionary<string, string> { ["openai:responseId"] = "r1" }
        });
        context.AddToolResult(call, "12:00");
        context.AddAssistant("It is noon.");
        return context;
    }

    [Fact]
    public void SaveLoad_RoundTripsAllFields()
    {
        var original = SampleConversation();

        var loaded = ConversationContext.Load(original.Save());

        Assert.Equal(4, loaded.Messages.Count);
        Assert.Equal([ChatRole.User, ChatRole.Assistant, ChatRole.Tool, ChatRole.Assistant], loaded.Messages.Select(m => m.Role));
        Assert.Equal("What time is it?", loaded.Messages[0].Content);

        var assistant = loaded.Messages[1];
        Assert.Null(assistant.Content);
        Assert.Equal("r1", assistant.Metadata!["openai:responseId"]);
        var call = Assert.Single(assistant.ToolCalls!);
        Assert.Equal("c1", call.Id);
        Assert.Equal("get_time", call.Name);
        Assert.Equal("""{"zone":"UTC"}""", call.ArgumentsJson);
        Assert.Equal("sig", call.Metadata!["gemini:thoughtSignature"]);

        var tool = loaded.Messages[2];
        Assert.Equal("c1", tool.ToolCallId);
        Assert.Equal("get_time", tool.ToolName);
        Assert.Equal("12:00", tool.Content);

        Assert.Equal("It is noon.", loaded.Messages[3].Content);
        Assert.Equal(original.Save(), loaded.Save());
    }

    [Fact]
    public void Save_WritesVersionedEnvelopeWithStringRolesAndNoNulls()
    {
        var json = SampleConversation().Save();

        using var doc = JsonDocument.Parse(json);
        Assert.Equal(ConversationContext.CurrentVersion, doc.RootElement.GetProperty("version").GetInt32());
        var messages = doc.RootElement.GetProperty("messages");
        Assert.Equal("User", messages[0].GetProperty("role").GetString());
        Assert.Equal("Tool", messages[2].GetProperty("role").GetString());
        Assert.False(messages[0].TryGetProperty("toolCalls", out _));
        Assert.False(messages[1].TryGetProperty("content", out _));
        Assert.False(messages[0].TryGetProperty("hasToolCalls", out _));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Load_NullOrBlank_GivesEmptyHistory(string? history)
    {
        var context = ConversationContext.Load(history);
        Assert.Empty(context.Messages);
        Assert.Equal("""{"version":1,"messages":[]}""", context.Save());
    }

    [Fact]
    public void Load_AcceptsBareMessageArray()
    {
        var context = ConversationContext.Load("""  [{"role":"User","content":"hi"},{"role":"Assistant","content":"hello"}]""");

        Assert.Equal(["hi", "hello"], context.Messages.Select(m => m.Content));
        Assert.Equal(ChatRole.Assistant, context.Messages[1].Role);
    }

    [Fact]
    public void Load_InvalidJson_Throws()
    {
        Assert.ThrowsAny<JsonException>(() => ConversationContext.Load("{not json"));
    }

    [Fact]
    public void TrimTo_KeepsToolCallPairsTogether()
    {
        var context = new ConversationContext();
        context.AddUser("u1");
        context.AddAssistant("a1");
        context.AddUser("u2");
        var call = new ToolCall("c1", "get_time", "{}");
        context.AddAssistantToolCalls([call]);
        context.AddToolResult(call, "12:00");
        context.AddAssistant("a2");

        // The last 2 messages start at the tool result, which would orphan it from its assistant call.
        context.TrimTo(2);

        Assert.Empty(context.Messages);
    }

    [Fact]
    public void TrimTo_StartsAtUserMessage_AndKeepsWholeToolRoundTrip()
    {
        var context = new ConversationContext();
        context.AddUser("u1");
        context.AddAssistant("a1");
        context.AddUser("u2");
        var call = new ToolCall("c1", "get_time", "{}");
        context.AddAssistantToolCalls([call]);
        context.AddToolResult(call, "12:00");
        context.AddAssistant("a2");
        context.AddUser("u3");

        context.TrimTo(5);

        Assert.Equal([ChatRole.User, ChatRole.Assistant, ChatRole.Tool, ChatRole.Assistant, ChatRole.User],
            context.Messages.Select(m => m.Role));
        Assert.Equal("u2", context.Messages[0].Content);
        Assert.Equal("c1", context.Messages[2].ToolCallId);
    }

    [Fact]
    public void TrimTo_SkipsForwardPastAssistantAndToolMessages()
    {
        var context = new ConversationContext();
        context.AddUser("u1");
        var call = new ToolCall("c1", "t", "{}");
        context.AddAssistantToolCalls([call]);
        context.AddToolResult(call, "r");
        context.AddAssistant("a1");
        context.AddUser("u2");
        context.AddAssistant("a2");

        context.TrimTo(4);

        Assert.Equal(["u2", "a2"], context.Messages.Select(m => m.Content));
    }

    [Fact]
    public void TrimTo_UnderLimit_IsNoOp()
    {
        var context = SampleConversation();
        context.TrimTo(10);
        Assert.Equal(4, context.Messages.Count);
    }

    [Fact]
    public void TrimTo_Negative_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ConversationContext().TrimTo(-1));
    }
}
