using Microsoft.Extensions.DependencyInjection;

namespace TravelManagement.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Registers Application-layer services: use-case handlers and validators.
    /// Feature registrations are added here as modules are built.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services;
    }
}
