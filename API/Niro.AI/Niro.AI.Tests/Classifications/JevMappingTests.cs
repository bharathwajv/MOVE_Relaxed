using System.Text.Json;
using Niro.AI.Classifications;
using Niro.AI.Jev;

namespace Niro.AI.Tests.Classifications;

public class JevMappingTests
{
    [Fact]
    public void ToBody_WritesSystemOneShape()
    {
        var request = ClassificationRequest.ForText(
            "My card was charged twice.",
            new NoulQuestion { Id = "is_urgent", Instructions = "Does this convey urgency?", Yes = "Needs a reply today." },
            ChoiceQuestion.FromLabels("department", "Which team should handle this?", "billing", "technical"),
            new ScoreQuestion
            {
                Id = "frustration",
                Instructions = "How frustrated is the customer?",
                Levels = ["Calm", "Frustrated", "Very angry"]
            });

        var body = JevMapping.ToBody(request, "jev-latest");

        Assert.Equal("My card was charged twice.", body["state"]!.GetValue<string>());
        Assert.Equal("jev-latest", body["model"]!.GetValue<string>());
        var questions = body["questions"]!.AsObject();
        Assert.Equal("noul", questions["is_urgent"]!["type"]!.GetValue<string>());
        Assert.Equal("Needs a reply today.", questions["is_urgent"]!["criteria"]!["true"]!.GetValue<string>());
        Assert.Equal("choice", questions["department"]!["type"]!.GetValue<string>());
        Assert.Null(questions["department"]!["criteria"]!["billing"]);
        Assert.Equal("score", questions["frustration"]!["type"]!.GetValue<string>());
        Assert.Equal("Very angry", questions["frustration"]!["criteria"]![2]!.GetValue<string>());
    }

    [Fact]
    public void ToResult_ReadsNoulChoiceAndScore()
    {
        using var document = JsonDocument.Parse("""
            {
              "model": "jev-1.13.0",
              "answers": {
                "is_urgent": { "type": "noul", "noul": 0.92 },
                "department": {
                  "type": "choice",
                  "choice": "billing",
                  "confidence": 0.81,
                  "probabilities": { "billing": 0.9, "technical": 0.1 }
                },
                "frustration": {
                  "type": "score",
                  "score": 1.6,
                  "confidence": 0.78,
                  "legend": { "0": "Calm", "1": "Frustrated", "2": "Very angry" },
                  "probabilities": { "0": 0.05, "1": 0.3, "2": 0.65 }
                }
              },
              "usage": { "input_tokens": 312, "output_tokens": 48 }
            }
            """);

        var result = JevMapping.ToResult(ProviderIds.Jev, document.RootElement, "req-1");

        Assert.Equal("jev-1.13.0", result.Model);
        Assert.Equal(312, result.InputTokens);
        Assert.Equal(48, result.OutputTokens);
        Assert.Equal("req-1", result.RequestId);
        Assert.Equal(0.92, result.Noul("is_urgent").Probability);
        Assert.Equal("billing", result.Choice("department").Label);
        Assert.Equal(0.81, result.Choice("department").Confidence);
        Assert.Equal(1.6, result.Score("frustration").Score);
        Assert.Equal("Frustrated", result.Score("frustration").Legend["1"]);
    }

    [Fact]
    public void EnsureValid_RejectsShortScoreRubric()
    {
        var request = ClassificationRequest.ForText(
            "hello",
            new ScoreQuestion { Id = "mood", Instructions = "How is the mood?", Levels = ["Fine"] });

        var ex = Assert.Throws<ArgumentException>(() => ClassificationValidation.EnsureValid(request));
        Assert.Contains("mood", ex.Message);
    }
}
