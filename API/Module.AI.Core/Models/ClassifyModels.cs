using System.Text.Json;

namespace Module.AI.Core.Models;

/// <summary>Body for <c>POST /api/ai/classifications</c>. Questions share one <see cref="State"/>.</summary>
public sealed class ClassifyRequest
{
    /// <summary>Text, object, or array to evaluate.</summary>
    public JsonElement State { get; set; }

    /// <summary>Overrides <c>AI:Jev:Model</c>. Default model is <c>jev-latest</c>.</summary>
    public string? Model { get; set; }

    public List<ClassifyQuestion> Questions { get; set; } = [];
}

public sealed class ClassifyQuestion
{
    public string Id { get; set; } = "";

    /// <summary><c>noul</c>, <c>choice</c>, or <c>score</c>.</summary>
    public string Type { get; set; } = "";

    public string Instructions { get; set; } = "";

    /// <summary>Noul only: what counts as yes.</summary>
    public string? Yes { get; set; }

    /// <summary>Noul only: what counts as no.</summary>
    public string? No { get; set; }

    /// <summary>Choice only. Labels are returned unchanged.</summary>
    public List<ClassifyOption>? Options { get; set; }

    /// <summary>Score only. Ordered rubric, low end first, two to ten levels.</summary>
    public List<string>? Levels { get; set; }
}

public sealed class ClassifyOption
{
    public string Label { get; set; } = "";
    public string? Description { get; set; }
}

public sealed class ClassifyResponse
{
    public string ProviderId { get; set; } = "";
    public string? Model { get; set; }
    public string? RequestId { get; set; }
    public int InputTokens { get; set; }
    public int OutputTokens { get; set; }
    public int TotalTokens { get; set; }
    public List<ClassifyAnswer> Answers { get; set; } = [];
}

public sealed class ClassifyAnswer
{
    public string Id { get; set; } = "";

    /// <summary><c>noul</c>, <c>choice</c>, or <c>score</c>.</summary>
    public string Type { get; set; } = "";

    /// <summary>Noul: probability that the answer is yes, from 0 to 1.</summary>
    public double? Probability { get; set; }

    /// <summary>Choice: the winning label.</summary>
    public string? Label { get; set; }

    /// <summary>Choice and score. Noul answers do not carry a confidence.</summary>
    public double? Confidence { get; set; }

    /// <summary>Score: probability-weighted position on the rubric. Can fall between levels.</summary>
    public double? Score { get; set; }

    public Dictionary<string, double>? Probabilities { get; set; }

    /// <summary>Score: level index to the description you sent.</summary>
    public Dictionary<string, string>? Legend { get; set; }
}
