using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using TravelManagement.Infrastructure.Persistence;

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

        services.AddDbContext<AppDbContext>(options => options.UseAppDatabase(connectionString));

        services.AddHealthChecks().AddDbContextCheck<AppDbContext>(name: "database", tags: ["ready"]);

        return services;
    }
}
