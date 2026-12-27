using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using Hangfire;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Module.AI;
using Module.Auth;
using Module.Common;
using Module.Extensions;
using Module.Infrastructure.Extensions;
using Scalar.AspNetCore;
using Shared.Infrastructure.Exceptions;
using Shared.Models;

namespace API;

public class Startup
{
    public Startup(IConfiguration configuration)
    {
        Configuration = configuration;
    }

    public IConfiguration Configuration { get; }

    // This method gets called by the runtime. Use this method to add services to the container.
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddSharedInfrastructure(Configuration);
        services.AddCommonModule(Configuration);
        services.AddAuthModule(Configuration);
        services.AddAiModule(Configuration);

        // Register Hangfire
        services.AddHangfire(configuration => configuration
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UseConfiguredJobStorage(Configuration));

        services.AddHangfireServer();

        //middleware
        services.AddSharedMiddleware();

        // Configure JWT Authentication
        services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                var jwt = TenantAppConfiguration.GetJwtSettingsSection(Configuration);
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwt["Issuer"],
                    ValidAudience = jwt["Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(jwt["Secret"] ?? "")),
                    ClockSkew = TimeSpan.Zero
                };
            });
        services.AddOpenApi("v1", options => { options.AddDocumentTransformer<BearerSecuritySchemeTransformer>(); });
        services.AddExceptionHandler<CustomExceptionHandler>();
        services.AddProblemDetails();
        services.AddCorsPolicy(Configuration);
        services.Configure<ApiBehaviorOptions>(options => { options.SuppressModelStateInvalidFilter = true; });
    }

    // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        app.UseHttpsRedirection();

        var uploadsPath = Path.Combine(Directory.GetCurrentDirectory(), "uploads");
        if (!Directory.Exists(uploadsPath)) Directory.CreateDirectory(uploadsPath);
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(uploadsPath),
            RequestPath = "/uploads"
        });

        app.UseRouting();
        app.UseSharedMiddleware();
        app.UseCorsPolicy();

        app.UseAuthentication();
        app.UseAuthorization();
        
        //seeding basic appinfo
        app.DoAppInfoSeeding().WaitAsync(CancellationToken.None);
        
        //to-do azure app settings always on - toggle to run jobs perfectly
        // Configure Hangfire Dashboard
        app.UseHangfireDashboard("/jobs", new DashboardOptions
        {
            //TO-DO only super admin should be able to access dashboard
            Authorization = new[] { new HangfireAuthorizationFilter() }
        });

        // Register recurring jobs
        // GameJobs.RegisterRecurringJobs();

        app.UseExceptionHandler();
        app.UseEndpoints(endpoints =>
        {
            endpoints.MapControllers();
            // if (env.IsDevelopment())
            {
                endpoints.MapOpenApi();
                endpoints.MapScalarApiReference(options => options.WithTitle(AppConstants.AppName + " Template.API")
                    .WithTheme(ScalarTheme.BluePlanet)
                    .Authentication = new ScalarAuthenticationOptions
                {
                    PreferredSecuritySchemes = new List<string> { "Bearer" }
                });
            }
        });
    }
}