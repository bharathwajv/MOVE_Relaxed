using Niro.AI.Agent;
using Niro.AI.Gemini;

namespace Niro.AI.Tests;

public class ExtraExtensionsTests
{
    [Fact]
    public void GetExtra_IgnoresKeyCase_EvenWithOrdinalDictionary()
    {
        var extra = new Dictionary<string, string>(StringComparer.Ordinal) { ["ThinkingBudget"] = " 512 " };

        Assert.Equal("512", extra.GetExtra("thinkingBudget"));
        Assert.True(extra.TryGetExtra<int>("THINKINGBUDGET", out var budget));
        Assert.Equal(512, budget);
    }

    [Fact]
    public void GetExtra_MissingBlankOrNull_ReturnsNull()
    {
        Dictionary<string, string>? none = null;
        var extra = new Dictionary<string, string> { ["key"] = "  " };

        Assert.Null(none.GetExtra("key"));
        Assert.Null(extra.GetExtra("key"));
        Assert.Null(extra.GetExtra("other"));
        Assert.False(extra.TryGetExtra<bool>("key", out _));
    }

    [Fact]
    public void TryGetExtra_UnparsableValue_ReturnsFalse()
    {
        var extra = new Dictionary<string, string> { ["generateAudio"] = "maybe" };

        Assert.False(extra.TryGetExtra<bool>("generateaudio", out var value));
        Assert.False(value);
    }

    [Fact]
    public void AgentRunOptions_UsesSameLookup()
    {
        var options = new AgentRunOptions { Extra = new Dictionary<string, string>(StringComparer.Ordinal) { ["ReasoningEffort"] = "high" } };

        Assert.Equal("high", options.GetExtra("reasoningEffort"));
    }

    [Fact]
    public void GeminiThinkingConfig_ReadsKeysCaseInsensitively()
    {
        var config = GeminiMapper.ThinkingConfig(new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["THINKINGBUDGET"] = "256"
        });

        Assert.Equal(256, config?.ThinkingBudget);
    }
}
