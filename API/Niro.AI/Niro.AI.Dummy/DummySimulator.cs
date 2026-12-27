using System.Text.Json.Nodes;
using Niro.AI.Chat;

namespace Niro.AI.Dummy;

/// <summary>Shared stand-in text, JSON and token estimates so complete and stream stay identical.</summary>
internal static class DummySimulator
{
    public const string ReplyPrefix = "Simulated reply: ";

    public static async Task DelayAsync(int milliseconds, CancellationToken ct)
    {
        if (milliseconds > 0)
            await Task.Delay(milliseconds, ct).ConfigureAwait(false);
    }

    public static string BuildText(ChatCompletionRequest request)
    {
        if (request.ResponseFormat is { } format)
            return BuildJson(format.Schema, request.Prompt);

        var text = ReplyPrefix + request.Prompt;
        var prior = request.History?.Count ?? 0;
        if (prior > 0)
            text += $" (with {prior} prior message(s))";
        if (!string.IsNullOrWhiteSpace(request.Instructions))
            text += $"\nInstructions: {request.Instructions}";

        if (request.MaxOutputTokens is > 0 && text.Length > request.MaxOutputTokens)
            text = text[..request.MaxOutputTokens.Value];
        return text;
    }

    public static ChatCompletionResult ToResult(ChatCompletionRequest request, string providerId, string model, string text) =>
        new()
        {
            Text = text,
            ProviderId = providerId,
            Model = model,
            FinishReason = "stop",
            InputTokens = Estimate(request.Prompt) + Estimate(request.Instructions) + EstimateHistory(request),
            OutputTokens = Estimate(text)
        };

    public static int Estimate(string? text) => Math.Max(1, (text?.Length ?? 0) / 4);

    public static IEnumerable<string> Chunks(string text)
    {
        if (text.Length == 0)
            yield break;

        var parts = text.Split(' ');
        for (var i = 0; i < parts.Length; i++)
            yield return i == 0 ? parts[i] : " " + parts[i];
    }

    public static string BuildJson(JsonNode schema, string prompt)
    {
        var node = Sample(schema, prompt, allowPrompt: true);
        return node?.ToJsonString() ?? "{}";
    }

    /// <summary>Fills a JSON schema with stand-in values. The first string property receives <paramref name="prompt"/>.</summary>
    public static JsonNode? Sample(JsonNode? schema, string prompt, bool allowPrompt)
    {
        if (schema is not JsonObject obj)
            return prompt;

        var type = obj["type"]?.GetValue<string>();
        if (type == "object" || obj["properties"] is JsonObject)
        {
            var result = new JsonObject();
            if (obj["properties"] is JsonObject props)
            {
                var firstString = allowPrompt;
                foreach (var (name, child) in props)
                {
                    var childType = child is JsonObject childObj ? childObj["type"]?.GetValue<string>() : null;
                    result[name] = Sample(child, prompt, firstString);
                    if (childType == "string")
                        firstString = false;
                }
            }

            return result;
        }

        if (type == "string" && obj["enum"] is JsonArray { Count: > 0 } names)
            return names[0]!.DeepClone();

        return type switch
        {
            "integer" => 1,
            "number" => 0.5,
            "boolean" => true,
            "array" => new JsonArray(),
            "string" when allowPrompt => prompt,
            "string" => "simulated",
            _ => "simulated"
        };
    }

    private static int EstimateHistory(ChatCompletionRequest request)
    {
        if (request.History is not { Count: > 0 } history)
            return 0;
        return history.Sum(message => Estimate(message.Content));
    }
}
