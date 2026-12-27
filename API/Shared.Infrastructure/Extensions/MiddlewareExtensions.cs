using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Module.Infrastructure.Middleware;

namespace Module.Infrastructure.Extensions;

public static class MiddlewareExtensions
{
    /// <summary>
    ///     Adds the logging and rate limiting middleware services to the service collection
    /// </summary>
    public static IServiceCollection AddSharedMiddleware(this IServiceCollection services)
    {
        // Register rate limiting services
        services.AddCustomRateLimiting();
        services.ConfigureMailing();
        return services;
    }

    /// <summary>
    ///     Configures the middleware pipeline with logging and rate limiting
    /// </summary>
    public static IApplicationBuilder UseSharedMiddleware(this IApplicationBuilder app)
    {
        // Add request logging middleware
        app.UseMiddleware<RequestLoggingMiddleware>();

        // Add rate limiting middleware
        app.UseRateLimiter();

        return app;
    }
}