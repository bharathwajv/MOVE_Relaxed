using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Module.AI.Core.Interfaces;
using Module.AI.Core.Models;

namespace Module.AI.Controllers;

/// <summary>
/// Example endpoints for Niro.AI. Every POST takes the same <see cref="AiRequest"/> and routes on <c>provider</c>.
/// Use <c>dummy</c> to exercise chat, streaming, agents, embeddings and image/video generation without an API key.
/// </summary>
[ApiController]
[Route("api/ai")]
[Tags("AI")]
public class AiController(IAiGateway gateway) : ControllerBase
{
    /// <summary>Registered chat providers and the generation operations each one supports.</summary>
    [HttpGet("providers")]
    public ActionResult<AiProvidersResponse> GetProviders() => Ok(gateway.GetProviders());

    /// <summary>One chat completion. Body: <c>{ "provider": "dummy", "prompt": "Hello" }</c>.</summary>
    [HttpPost("chat")]
    public async Task<ActionResult<AiChatResponse>> Chat([FromBody] AiRequest request, CancellationToken ct) =>
        Ok(await gateway.CompleteAsync(request, ct));

    /// <summary>
    /// Server-sent events. Dummy and DeepSeek stream the reply as it is generated. Other providers emit the completed reply as one chunk,
    /// then a final event with <c>done: true</c> and token counts. The event shape is the same either way.
    /// </summary>
    [HttpPost("chat/stream")]
    public IResult StreamChat([FromBody] AiRequest request, CancellationToken ct) =>
        TypedResults.ServerSentEvents(gateway.StreamChatAsync(request, ct));

    /// <summary>Structured JSON using the fixed <see cref="SampleClassification"/> schema.</summary>
    [HttpPost("chat/json")]
    public async Task<ActionResult<AiJsonResponse>> ChatJson([FromBody] AiRequest request, CancellationToken ct) =>
        Ok(await gateway.CompleteJsonAsync(request, ct));

    /// <summary>
    /// Agent turn with the demo Echo and GetTime tools. Send the returned <c>sessionId</c> on the next call to continue.
    /// With <c>provider: dummy</c>, include <c>Echo</c> or <c>GetTime</c> in the prompt to choose the tool.
    /// </summary>
    [HttpPost("agent")]
    public async Task<ActionResult<AiAgentResponse>> Agent([FromBody] AiRequest request, CancellationToken ct) =>
        Ok(await gateway.RunAgentAsync(request, ct));

    /// <summary>Embeddings. Send <c>prompt</c> or <c>texts</c>. Anthropic and DeepSeek have no embedding API.</summary>
    [HttpPost("embeddings")]
    public async Task<ActionResult<AiEmbeddingResponse>> Embeddings([FromBody] AiRequest request, CancellationToken ct) =>
        Ok(await gateway.EmbedAsync(request, ct));

    /// <summary>
    /// Image or video generation. Images return <c>Succeeded</c> immediately.
    /// Video returns <c>Processing</c> and a <c>providerJobId</c> to poll with <c>GET /api/ai/generate/{provider}/{providerJobId}</c>.
    /// </summary>
    [HttpPost("generate")]
    public async Task<ActionResult<AiGenerationResponse>> Generate([FromBody] AiRequest request, CancellationToken ct) =>
        Ok(await gateway.GenerateAsync(request, ct));

    [HttpGet("generate/{provider}/{providerJobId}")]
    public async Task<ActionResult<AiGenerationResponse>> GenerationStatus(
        string provider, string providerJobId, CancellationToken ct) =>
        Ok(await gateway.GetGenerationStatusAsync(provider, providerJobId, ct));
}
