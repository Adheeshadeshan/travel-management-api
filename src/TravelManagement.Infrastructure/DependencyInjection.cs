using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using TravelManagement.Infrastructure.Persistence;
using TravelManagement.Application.Abstractions;
using TravelManagement.Infrastructure.Identity;
using TravelManagement.Infrastructure.Persistence.Interceptors;

namespace TravelManagement.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Registers Infrastructure services: persistence (EF Core + Npgsql), identity,
    /// file storage, email and payment adapters. Added as each concern is implemented.
    /// </summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var connectionString = configuration.GetConnectionString("Default");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'Default' is not configured. " +
                "Set it with 'dotnet user-secrets set \"ConnectionStrings:Default\" \"...\" " +
                "--project src/TravelManagement.Api' (see README).");
        }

        services.AddSingleton(TimeProvider.System);
        services.AddScoped<ICurrentUser, AnonymousCurrentUser>();
        services.AddScoped<AuditInterceptor>();

        services.AddDbContext<AppDbContext>((provider, options) => options
            .UseAppDatabase(connectionString)
            .AddInterceptors(provider.GetRequiredService<AuditInterceptor>()));

        services.AddHealthChecks().AddDbContextCheck<AppDbContext>(name: "database", tags: ["ready"]);

        return services;
    }
}
