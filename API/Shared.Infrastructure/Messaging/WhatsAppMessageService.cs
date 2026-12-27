using System;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

public class WhatsAppMessageService(
    IOptions<MessageOptions> settings,
    ILogger<WhatsAppMessageService> logger,
    HttpClient httpClient) : IMessageService
{
    private readonly MessageOptions _settings = settings.Value ?? new MessageOptions();

    public async Task<bool> SendAsync(MessageRequest request, CancellationToken ct)
    {
        //to implement
        return false;
    }
}