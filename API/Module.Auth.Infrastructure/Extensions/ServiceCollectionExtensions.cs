using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Module.Auth.Core.Interfaces;
using Module.Extensions;
using Module.Auth.Core.Interfaces.Module.Auth.Core.Interfaces;
using Module.Auth.Core.Settings;
using Module.Auth.Infrastructure.Persistence;
using Module.Auth.Infrastructure.Persistence.Repositories;
using Module.Auth.Infrastructure.Services;
using Module.Extensions;

namespace Module.Auth.Infrastructure.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAuthInfrastructure(this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDatabaseContext<AuthDbContext>(configuration);
        // Register repositories
        services.AddScoped<IUserRepository, UserRepository>();
        // Register services
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IReferralService, ReferralService>();
        services.AddScoped<IReferralBonusService, ReferralBonusService>();

        // Configure JWT settings
        services.Configure<JwtSettings>(TenantAppConfiguration.GetJwtSettingsSection(configuration));
        return services;
    }
}