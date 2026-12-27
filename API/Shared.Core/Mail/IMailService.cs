using System.Threading;
using System.Threading.Tasks;

public interface IMailService
{
    Task SendAsync(MailRequest request, CancellationToken ct);
}
