using System.Text.Json;
using System.Text.Json.Nodes;
using Niro.AI.Classifications;

namespace Niro.AI.Jev;

/// <summary>Maps <see cref="ClassificationRequest"/> to the System One wire body and the JSON response back.</summary>
internal static class JevMapping
{
    public static JsonObject ToBody(ClassificationRequest request, string model)
    {
        ClassificationValidation.EnsureValid(request);
        var questions = new JsonObject();
        foreach (var question in request.Questions)
            questions[question.Id] = ToQuestion(question);

        return new JsonObject
        {
            ["state"] = request.State.DeepClone(),
            ["model"] = model,
            ["questions"] = questions
        };
    }

    public static ClassificationResult ToResult(string providerId, JsonElement root, string? requestId)
    {
        var answers = new Dictionary<string, ClassificationAnswer>(StringComparer.Ordinal);
        if (root.TryGetProperty("answers", out var answersElement) && answersElement.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in answersElement.EnumerateObject())
            {
                if (ToAnswer(property.Name, property.Value) is { } answer)
                    answers[property.Name] = answer;
            }
        }

        var usage = root.TryGetProperty("usage", out var usageElement) ? usageElement : default;
        return new ClassificationResult
        {
            ProviderId = providerId,
            Model = root.TryGetProperty("model", out var model) ? model.GetString() : null,
            Answers = answers,
            InputTokens = ReadInt(usage, "input_tokens"),
            OutputTokens = ReadInt(usage, "output_tokens"),
            RequestId = requestId
        };
    }

    private static JsonObject ToQuestion(ClassificationQuestion question) => question switch
    {
        NoulQuestion noul => Noul(noul),
        ChoiceQuestion choice => Choice(choice),
        ScoreQuestion score => Score(score),
        _ => throw new ArgumentException($"Unsupported question type '{question.GetType().Name}'.")
    };

    private static JsonObject Noul(NoulQuestion question)
    {
        var body = new JsonObject
        {
            ["type"] = "noul",
            ["instructions"] = question.Instructions
        };
        if (question.Yes is not null || question.No is not null)
        {
            var criteria = new JsonObject();
            if (question.Yes is not null) criteria["true"] = question.Yes;
            if (question.No is not null) criteria["false"] = question.No;
            body["criteria"] = criteria;
        }

        return body;
    }

    private static JsonObject Choice(ChoiceQuestion question)
    {
        var criteria = new JsonObject();
        foreach (var option in question.Options)
            criteria[option.Label] = option.Description is null ? null : JsonValue.Create(option.Description);

        return new JsonObject
        {
            ["type"] = "choice",
            ["instructions"] = question.Instructions,
            ["criteria"] = criteria
        };
    }

    private static JsonObject Score(ScoreQuestion question)
    {
        var criteria = new JsonArray();
        foreach (var level in question.Levels)
            criteria.Add(level);

        return new JsonObject
        {
            ["type"] = "score",
            ["instructions"] = question.Instructions,
            ["criteria"] = criteria
        };
    }

    private static ClassificationAnswer? ToAnswer(string id, JsonElement element)
    {
        var type = element.TryGetProperty("type", out var typeElement) ? typeElement.GetString() : null;
        return type switch
        {
            "noul" => new NoulAnswer
            {
                Id = id,
                Probability = element.TryGetProperty("noul", out var noul) && noul.TryGetDouble(out var probability) ? probability : 0
            },
            "choice" => new ChoiceAnswer
            {
                Id = id,
                Label = element.TryGetProperty("choice", out var label) ? label.GetString() ?? "" : "",
                Confidence = ReadDouble(element, "confidence"),
                Probabilities = ReadDoubles(element, "probabilities")
            },
            "score" => new ScoreAnswer
            {
                Id = id,
                Score = ReadDouble(element, "score"),
                Confidence = ReadDouble(element, "confidence"),
                Legend = ReadStrings(element, "legend"),
                Probabilities = ReadDoubles(element, "probabilities")
            },
            _ => null
        };
    }

    private static int ReadInt(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object
        && element.TryGetProperty(name, out var value)
        && value.TryGetInt32(out var number)
            ? number
            : 0;

    private static double ReadDouble(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.TryGetDouble(out var number) ? number : 0;

    private static Dictionary<string, double> ReadDoubles(JsonElement element, string name)
    {
        var map = new Dictionary<string, double>(StringComparer.Ordinal);
        if (!element.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Object)
            return map;

        foreach (var property in value.EnumerateObject())
        {
            if (property.Value.TryGetDouble(out var number))
                map[property.Name] = number;
        }

        return map;
    }

    private static Dictionary<string, string> ReadStrings(JsonElement element, string name)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        if (!element.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Object)
            return map;

        foreach (var property in value.EnumerateObject())
        {
            map[property.Name] = property.Value.ValueKind == JsonValueKind.String
                ? property.Value.GetString() ?? ""
                : property.Value.GetRawText();
        }

        return map;
    }
}
