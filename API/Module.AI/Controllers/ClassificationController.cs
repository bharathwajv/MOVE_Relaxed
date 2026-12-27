using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Module.AI.Core.Interfaces;
using Module.AI.Core.Models;

namespace Module.AI.Controllers;

/// <summary>
/// Jev classifications. One POST evaluates every question against the same state.
/// Requires <c>AI:Jev:ApiKey</c>.
/// </summary>
[ApiController]
[Route("api/ai/classifications")]
[Tags("AI")]
public class ClassificationController(IClassificationGateway gateway) : ControllerBase
{
    /// <summary>
    /// Ask noul, choice, and score questions about one state.
    /// A noul returns a yes-probability. A choice returns one of your labels. A score returns a position on your rubric.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<ClassifyResponse>> Classify([FromBody] ClassifyRequest request, CancellationToken ct) =>
        Ok(await gateway.ClassifyAsync(request, ct));
}
