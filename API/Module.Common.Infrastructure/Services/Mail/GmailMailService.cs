using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using MimeKit;
using Module.Common.Core.Interfaces;

namespace Module.Common.Infrastructure.Services.Mail;

public class GmailMailService(IAppInfoService appInfoService, ILogger<GmailMailService> logger) : IMailService
{
    private EmailSettings? _cachedSettings;
    private DateTime _settingsLoadedAtUtc;

    public async Task SendAsync(MailRequest request, CancellationToken ct)
    {
        var settings = await GetEmailSettingsAsync(ct);

        using var email = new MimeMessage();

        email.From.Add(new MailboxAddress(request.DisplayName ?? settings.Username, request.From ?? settings.Username));

        foreach (var address in request.To)
            email.To.Add(MailboxAddress.Parse(address));

        if (!string.IsNullOrEmpty(request.ReplyTo))
            email.ReplyTo.Add(new MailboxAddress(request.ReplyToName, request.ReplyTo));

        if (request.Bcc != null)
            foreach (var address in request.Bcc.Where(bccValue => !string.IsNullOrWhiteSpace(bccValue)))
                email.Bcc.Add(MailboxAddress.Parse(address.Trim()));

        if (request.Cc != null)
            foreach (var address in request.Cc.Where(ccValue => !string.IsNullOrWhiteSpace(ccValue)))
                email.Cc.Add(MailboxAddress.Parse(address.Trim()));

        if (request.Headers != null)
            foreach (var header in request.Headers)
                email.Headers.Add(header.Key, header.Value);

        var builder = new BodyBuilder
        {
            HtmlBody = request.Body
        };

        email.Sender = new MailboxAddress(request.DisplayName ?? settings.Username, request.From ?? settings.Username);
        email.Subject = request.Subject;

        if (request.AttachmentData != null)
            foreach (var attachmentInfo in request.AttachmentData)
            {
                using var stream = new MemoryStream();
                await stream.WriteAsync(attachmentInfo.Value, ct);
                stream.Position = 0;
                await builder.Attachments.AddAsync(attachmentInfo.Key, stream, ct);
            }

        email.Body = builder.ToMessageBody();

        using var client = new SmtpClient();
        try
        {
            var socketOptions = settings.UseSsl
                ? SecureSocketOptions.SslOnConnect
                : SecureSocketOptions.StartTlsWhenAvailable;
            await client.ConnectAsync(settings.Server, settings.Port, socketOptions, ct);
            await client.AuthenticateAsync(settings.Username, settings.Password, ct);
            await client.SendAsync(email, ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error sending email via Gmail: {Message}", ex.Message);
            throw;
        }
        finally
        {
            await client.DisconnectAsync(true, ct);
        }
    }

    private async Task<EmailSettings> GetEmailSettingsAsync(CancellationToken ct)
    {
        if (_cachedSettings != null && DateTime.UtcNow - _settingsLoadedAtUtc < TimeSpan.FromMinutes(5))
            return _cachedSettings;

        var appInfo = await appInfoService.GetAppInfoAsync("EmailSettings");
        if (appInfo == null || string.IsNullOrWhiteSpace(appInfo.Value))
            throw new InvalidOperationException("EmailSettings not configured in Common.AppInfo.");

        var settings = JsonSerializer.Deserialize<EmailSettings>(appInfo.Value, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        if (settings == null)
            throw new InvalidOperationException("Failed to parse EmailSettings from Common.AppInfo.");

        _cachedSettings = settings;
        _settingsLoadedAtUtc = DateTime.UtcNow;
        return settings;
    }

    private sealed class EmailSettings
    {
        public string Server { get; set; }
        public int Port { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }
        public bool UseSsl { get; set; } = true;
    }
}