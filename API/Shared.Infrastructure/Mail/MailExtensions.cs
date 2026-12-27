using Microsoft.Extensions.DependencyInjection;

internal static class MailExtensions
{
    internal static IServiceCollection ConfigureMailing(this IServiceCollection services)
    {
        services.AddHttpClient();
        // services.AddTransient<IMailService, SmtpMailService>();
        // services.AddOptions<MailOptions>().BindConfiguration(nameof(MailOptions));

        services.AddScoped<IMessageService, WhatsAppMessageService>();
        services.AddOptions<MessageOptions>().BindConfiguration(nameof(MessageOptions));

        return services;
    }
}