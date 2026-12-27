using System.Net;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Module.AI.Core.Interfaces;
using Module.AI.Core.Models;
using Module.AI.Infrastructure.Tools;
using Niro.AI;
using Niro.AI.Agent;
using Niro.AI.Chat;
using Niro.AI.Embeddings;
using Niro.AI.Generation;
using Shared.Core;

namespace Module.AI.Infrastructure.Services;

public sealed class AiGateway(
    IServiceProvider services,
    IOptions<NiroAIOptions> options,
    IAgentOrchestratorFactory orchestrators,
    IGenerationProviderRegistry generators,
    DemoTools tools,
    ISessionHistoryStore history) : IAiGateway
{
    private const int MaxInlineBytes = 512 * 1024;

    public AiProvidersResponse GetProviders() => new()
    {
        DefaultProvider = options.Value.DefaultChatProvider,
        ChatProviders = orchestrators.AvailableProviders.ToList(),
        GenerationProviders = generators.Providers.Select(provider => new AiGenerationProviderInfo
        {
            ProviderId = provider.Capabilities.ProviderId,
            Modalities = provider.Capabilities.Modalities.Select(modality => modality.ToString()).ToList(),
            Operations = Operations(provider.Capabilities)
        }).ToList()
    };

    public async Task<AiChatResponse> CompleteAsync(AiRequest request, CancellationToken ct = default)
    {
        var chat = GetChat(RequirePrompt(request).Provider);
        var result = await chat.CompleteAsync(MapChat(request), ct);
        return MapChat(result);
    }

    public IAsyncEnumerable<AiStreamEvent> StreamChatAsync(AiRequest request, CancellationToken ct = default)
    {
        var chat = GetChat(RequirePrompt(request).Provider);
        return Stream(chat, MapChat(request), ct);
    }

    public async Task<AiJsonResponse> CompleteJsonAsync(AiRequest request, CancellationToken ct = default)
    {
        var chat = GetChat(RequirePrompt(request).Provider);
        var value = await chat.CompleteJsonAsync<SampleClassification>(request.Prompt!, request.Instructions, ct);
        return new AiJsonResponse { ProviderId = chat.ProviderId, Model = request.Model, Value = value };
    }

    public async Task<AiAgentResponse> RunAgentAsync(AiRequest request, CancellationToken ct = default)
    {
        RequirePrompt(request);
        IAgentOrchestrator orchestrator;
        try
        {
            orchestrator = orchestrators.Get(request.Provider);
        }
        catch (InvalidOperationException ex)
        {
            throw BadRequest(ex.Message);
        }

        var sessionId = string.IsNullOrWhiteSpace(request.SessionId)
            ? Guid.NewGuid().ToString("N")
            : request.SessionId;
        var context = orchestrator.CreateConversationContext(await history.LoadAsync(sessionId, ct));
        var result = await orchestrator.ExecuteAsync(
            context,
            request.UseTools == false ? null : tools,
            request.Instructions ?? "You are a demo assistant. Use Echo or GetTime when the prompt names that tool.",
            request.Prompt!,
            new AgentRunOptions
            {
                Model = request.Model,
                Temperature = request.Temperature,
                MaxOutputTokens = request.MaxOutputTokens,
                MaxIterations = request.MaxIterations ?? AgentRunOptions.DefaultMaxIterations
            },
            ct);

        var saved = context.Save();
        await history.SaveAsync(sessionId, saved, ct);
        return new AiAgentResponse
        {
            SessionId = sessionId,
            ProviderId = result.ProviderId,
            Result = result.Result,
            ToolCalls = result.ToolCalls,
            Iterations = result.Iterations,
            MaxIterationsReached = result.MaxIterationsReached,
            InputTokens = result.InputTokenCount,
            OutputTokens = result.OutputTokenCount,
            TotalTokens = result.TotalTokens,
            History = saved
        };
    }

    public async Task<AiEmbeddingResponse> EmbedAsync(AiRequest request, CancellationToken ct = default)
    {
        if (request is null)
            throw BadRequest("Request body is required.");
        var texts = request.Texts is { Count: > 0 }
            ? request.Texts
            : string.IsNullOrWhiteSpace(request.Prompt) ? null : new List<string> { request.Prompt };
        if (texts is null)
            throw BadRequest("Send Prompt or Texts to embed.");

        var id = ResolveProviderId(request.Provider);
        var embedding = services.GetKeyedService<IEmbedding>(id)
            ?? throw BadRequest($"Provider '{id}' does not support embeddings.");
        var vectors = await embedding.GenerateEmbeddingsAsync(texts, new EmbeddingOptions
        {
            Model = request.Model,
            Dimensions = request.Dimensions,
            TaskType = request.TaskType
        }, ct);

        return new AiEmbeddingResponse
        {
            ProviderId = embedding.ProviderId,
            Dimensions = vectors.Count == 0 ? 0 : vectors[0].Length,
            Vectors = vectors
        };
    }

    public async Task<AiGenerationResponse> GenerateAsync(AiRequest request, CancellationToken ct = default)
    {
        if (request is null)
            throw BadRequest("Request body is required.");
        if (string.IsNullOrWhiteSpace(request.Prompt))
            throw BadRequest("Prompt is required.");
        if (!Enum.TryParse<GenerationOperation>(request.Operation, ignoreCase: true, out var operation))
            throw BadRequest("Operation must be TextToImage, ImageEdit, ImageToImage, TextToVideo or ImageToVideo.");

        var provider = GetGenerator(request.Provider);
        GenerationResult result;
        try
        {
            result = await provider.SubmitAsync(new GenerationRequest
            {
                Operation = operation,
                Prompt = request.Prompt,
                NegativePrompt = request.NegativePrompt,
                AspectRatio = request.AspectRatio,
                Quality = request.Quality,
                DurationSec = request.DurationSec,
                Count = request.Count,
                Model = request.Model,
                ReferenceImage = DecodeAsset(request.ReferenceImageBase64, request.ReferenceMimeType),
                MaskImage = DecodeAsset(request.MaskImageBase64, "image/png"),
                MaskFormat = ParseMask(request.MaskFormat)
            }, ct);
        }
        catch (FormatException)
        {
            throw BadRequest("ReferenceImageBase64 or MaskImageBase64 is not valid base64.");
        }

        return Map(result);
    }

    public async Task<AiGenerationResponse> GetGenerationStatusAsync(
        string provider, string providerJobId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(providerJobId))
            throw BadRequest("Provider job id is required.");
        var result = await GetGenerator(provider).CheckStatusAsync(providerJobId, ct);
        return Map(result);
    }

    private async IAsyncEnumerable<AiStreamEvent> Stream(
        IChatCompletion chat,
        ChatCompletionRequest request,
        [EnumeratorCancellation] CancellationToken ct)
    {
        if (chat is IStreamingChatCompletion streaming)
        {
            await foreach (var update in streaming.StreamAsync(request, ct))
            {
                var streamed = Map(update);
                streamed.ProviderId ??= chat.ProviderId;
                yield return streamed;
            }

            yield break;
        }

        var result = await chat.CompleteAsync(request, ct);
        yield return new AiStreamEvent
        {
            Delta = result.Text,
            ProviderId = result.ProviderId,
            Model = result.Model
        };
        yield return Map(new ChatStreamUpdate { Done = true, Result = result });
    }

    private IChatCompletion GetChat(string? providerId)
    {
        var id = ResolveProviderId(providerId);
        try
        {
            return services.GetRequiredKeyedService<IChatCompletion>(id);
        }
        catch (InvalidOperationException ex)
        {
            throw BadRequest(ex.Message);
        }
    }

    private IGenerationProvider GetGenerator(string? providerId)
    {
        var id = ResolveProviderId(providerId);
        return generators.Get(id)
            ?? throw BadRequest($"Provider '{id}' does not support image or video generation.");
    }

    private string ResolveProviderId(string? providerId)
    {
        if (string.IsNullOrWhiteSpace(providerId))
        {
            try
            {
                return orchestrators.Get().ProviderId;
            }
            catch (InvalidOperationException ex)
            {
                throw BadRequest(ex.Message);
            }
        }

        var match = orchestrators.AvailableProviders
            .FirstOrDefault(id => string.Equals(id, providerId, StringComparison.OrdinalIgnoreCase));
        return match ?? throw BadRequest(
            $"No AI provider '{providerId}' is registered. Available: [{string.Join(", ", orchestrators.AvailableProviders)}].");
    }

    private static AiRequest RequirePrompt(AiRequest request)
    {
        if (request is null)
            throw BadRequest("Request body is required.");
        if (string.IsNullOrWhiteSpace(request.Prompt))
            throw BadRequest("Prompt is required.");
        return request;
    }

    private static ChatCompletionRequest MapChat(AiRequest request) => new()
    {
        Prompt = request.Prompt!,
        Instructions = request.Instructions,
        Model = request.Model,
        Temperature = request.Temperature,
        MaxOutputTokens = request.MaxOutputTokens,
        History = MapHistory(request.History)
    };

    private static List<ChatMessage>? MapHistory(List<AiHistoryMessage>? history)
    {
        if (history is not { Count: > 0 })
            return null;

        var messages = new List<ChatMessage>(history.Count);
        foreach (var message in history)
        {
            if (!Enum.TryParse<ChatRole>(message.Role, ignoreCase: true, out var role))
                throw BadRequest("History role must be User, Assistant or Tool.");
            messages.Add(new ChatMessage { Role = role, Content = message.Content });
        }

        return messages;
    }

    private static AiChatResponse MapChat(ChatCompletionResult result) => new()
    {
        ProviderId = result.ProviderId,
        Model = result.Model,
        Text = result.Text,
        FinishReason = result.FinishReason,
        InputTokens = result.InputTokens,
        CachedInputTokens = result.CachedInputTokens,
        OutputTokens = result.OutputTokens,
        TotalTokens = result.TotalTokens
    };

    private static AiStreamEvent Map(ChatStreamUpdate update)
    {
        if (!update.Done || update.Result is not { } result)
            return new AiStreamEvent { Delta = update.Delta };

        return new AiStreamEvent
        {
            Delta = update.Delta,
            Done = true,
            Text = result.Text,
            ProviderId = result.ProviderId,
            Model = result.Model,
            FinishReason = result.FinishReason,
            InputTokens = result.InputTokens,
            OutputTokens = result.OutputTokens,
            TotalTokens = result.TotalTokens
        };
    }

    private static AiGenerationResponse Map(GenerationResult result) => new()
    {
        JobId = result.JobId,
        ProviderId = result.ProviderId,
        Status = result.Status.ToString(),
        ProviderJobId = result.ProviderJobId,
        ErrorCode = result.Error?.Code,
        ErrorMessage = result.Error?.Message,
        ErrorRetryable = result.Error?.Retryable,
        Outputs = result.Outputs?.Select(MapAsset).ToList() ?? []
    };

    private static AiAsset MapAsset(AssetRef asset)
    {
        var dto = new AiAsset
        {
            MimeType = asset.MimeType,
            Uri = asset.Uri?.ToString(),
            AssetId = asset.AssetId
        };
        if (asset.Bytes is { Length: > 0 } bytes)
        {
            dto.ByteLength = bytes.Length;
            if (bytes.Length <= MaxInlineBytes)
                dto.Base64 = Convert.ToBase64String(bytes);
        }

        return dto;
    }

    private static AssetRef? DecodeAsset(string? base64, string? mimeType)
    {
        if (string.IsNullOrWhiteSpace(base64))
            return null;
        return AssetRef.FromBytes(Convert.FromBase64String(base64), string.IsNullOrWhiteSpace(mimeType) ? "image/png" : mimeType);
    }

    private static MaskFormat ParseMask(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return MaskFormat.TransparentIsEdit;
        if (!Enum.TryParse<MaskFormat>(value, ignoreCase: true, out var format))
            throw BadRequest("MaskFormat must be TransparentIsEdit or WhiteIsEdit.");
        return format;
    }

    private static List<string> Operations(ProviderCapabilities capabilities)
    {
        var operations = new List<string>();
        if (capabilities.Operations.TextToImage == true) operations.Add(nameof(GenerationOperation.TextToImage));
        if (capabilities.Operations.ImageEdit == true) operations.Add(nameof(GenerationOperation.ImageEdit));
        if (capabilities.Operations.ImageToImage == true) operations.Add(nameof(GenerationOperation.ImageToImage));
        if (capabilities.Operations.TextToVideo == true) operations.Add(nameof(GenerationOperation.TextToVideo));
        if (capabilities.Operations.ImageToVideo == true) operations.Add(nameof(GenerationOperation.ImageToVideo));
        return operations;
    }

    private static CustomException BadRequest(string message) =>
        new(message, statusCode: HttpStatusCode.BadRequest);
}
