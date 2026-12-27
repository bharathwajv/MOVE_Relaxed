using Microsoft.Extensions.DependencyInjection;

internal static class MessagingExtensions
{
    internal static IServiceCollection ConfigureMessaging(this IServiceCollection services)
    {
        services.AddTransient<IMailService, SmtpMailService>();
        services.AddOptions<MailOptions>().BindConfiguration(nameof(MailOptions));

        services.AddTransient<IMessageService, WhatsAppMessageService>();
        services.AddOptions<MessageOptions>().BindConfiguration(nameof(MessageOptions));

        return services;
    }
}