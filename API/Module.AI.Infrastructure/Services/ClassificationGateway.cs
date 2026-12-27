using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Module.AI.Core.Interfaces;
using Module.AI.Core.Models;
using Niro.AI;
using Niro.AI.Classifications;
using Shared.Core;

namespace Module.AI.Infrastructure.Services;

public sealed class ClassificationGateway(IServiceProvider services) : IClassificationGateway
{
    public async Task<ClassifyResponse> ClassifyAsync(ClassifyRequest request, CancellationToken ct = default)
    {
        if (request is null)
            throw BadRequest("Request body is required.");
        if (request.State.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
            throw BadRequest("State is required.");
        if (request.Questions is not { Count: > 0 })
            throw BadRequest("At least one question is required.");

        var classifier = services.GetKeyedService<IClassification>(ProviderIds.Jev)
            ?? throw BadRequest("Jev classification is not registered. Set 'AI:Jev:ApiKey'.");

        ClassificationResult result;
        try
        {
            result = await classifier.ClassifyAsync(ToRequest(request), ct);
        }
        catch (ArgumentException ex)
        {
            throw BadRequest(ex.Message);
        }

        return ToResponse(result);
    }

    private static ClassificationRequest ToRequest(ClassifyRequest request)
    {
        var state = JsonNode.Parse(request.State.GetRawText())
            ?? throw BadRequest("State is required.");

        return new ClassificationRequest
        {
            State = state,
            Model = request.Model,
            Questions = request.Questions.Select(ToQuestion).ToArray()
        };
    }

    private static ClassificationQuestion ToQuestion(ClassifyQuestion question)
    {
        if (string.IsNullOrWhiteSpace(question.Id))
            throw BadRequest("Every question needs an id.");

        return question.Type.Trim().ToLowerInvariant() switch
        {
            "noul" => new NoulQuestion
            {
                Id = question.Id,
                Instructions = question.Instructions,
                Yes = question.Yes,
                No = question.No
            },
            "choice" => new ChoiceQuestion
            {
                Id = question.Id,
                Instructions = question.Instructions,
                Options = (question.Options ?? [])
                    .Select(option => new ChoiceOption(option.Label, option.Description))
                    .ToArray()
            },
            "score" => new ScoreQuestion
            {
                Id = question.Id,
                Instructions = question.Instructions,
                Levels = question.Levels ?? []
            },
            _ => throw BadRequest($"Question '{question.Id}' has type '{question.Type}'. Use noul, choice, or score.")
        };
    }

    private static ClassifyResponse ToResponse(ClassificationResult result) => new()
    {
        ProviderId = result.ProviderId,
        Model = result.Model,
        RequestId = result.RequestId,
        InputTokens = result.InputTokens,
        OutputTokens = result.OutputTokens,
        TotalTokens = result.TotalTokens,
        Answers = result.Answers.Values.Select(ToAnswer).ToList()
    };

    private static ClassifyAnswer ToAnswer(ClassificationAnswer answer) => answer switch
    {
        NoulAnswer noul => new ClassifyAnswer { Id = noul.Id, Type = "noul", Probability = noul.Probability },
        ChoiceAnswer choice => new ClassifyAnswer
        {
            Id = choice.Id,
            Type = "choice",
            Label = choice.Label,
            Confidence = choice.Confidence,
            Probabilities = new Dictionary<string, double>(choice.Probabilities)
        },
        ScoreAnswer score => new ClassifyAnswer
        {
            Id = score.Id,
            Type = "score",
            Score = score.Score,
            Confidence = score.Confidence,
            Probabilities = new Dictionary<string, double>(score.Probabilities),
            Legend = new Dictionary<string, string>(score.Legend)
        },
        _ => new ClassifyAnswer { Id = answer.Id, Type = "unknown" }
    };

    private static CustomException BadRequest(string message) =>
        new(message, statusCode: HttpStatusCode.BadRequest);
}
