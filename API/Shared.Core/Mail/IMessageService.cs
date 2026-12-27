using System.Threading;
using System.Threading.Tasks;

public interface IMessageService
{
    Task<bool> SendAsync(MessageRequest request, CancellationToken ct);
}