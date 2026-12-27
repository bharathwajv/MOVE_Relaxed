using Module.AI.Core.Models;

namespace Module.AI.Core.Interfaces;

public interface IClassificationGateway
{
    Task<ClassifyResponse> ClassifyAsync(ClassifyRequest request, CancellationToken ct = default);
}
