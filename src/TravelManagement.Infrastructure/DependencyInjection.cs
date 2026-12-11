using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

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

        return services;
    }
}
