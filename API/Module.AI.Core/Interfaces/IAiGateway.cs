using Module.AI.Core.Models;

namespace Module.AI.Core.Interfaces;

public interface IAiGateway
{
    AiProvidersResponse GetProviders();

    Task<AiChatResponse> CompleteAsync(AiRequest request, CancellationToken ct = default);

    IAsyncEnumerable<AiStreamEvent> StreamChatAsync(AiRequest request, CancellationToken ct = default);

    Task<AiJsonResponse> CompleteJsonAsync(AiRequest request, CancellationToken ct = default);

    Task<AiAgentResponse> RunAgentAsync(AiRequest request, CancellationToken ct = default);

    Task<AiEmbeddingResponse> EmbedAsync(AiRequest request, CancellationToken ct = default);

    Task<AiGenerationResponse> GenerateAsync(AiRequest request, CancellationToken ct = default);

    Task<AiGenerationResponse> GetGenerationStatusAsync(string provider, string providerJobId, CancellationToken ct = default);
}
