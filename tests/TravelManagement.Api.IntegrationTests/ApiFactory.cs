using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace TravelManagement.Api.IntegrationTests;

/// <summary>
/// Hosts the API in memory for integration tests, with test-only settings,
/// so the tests never depend on a developer's user secrets (CI has none).
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    // Dummy value: nothing in these tests opens a database connection.
    private const string TestConnectionString =
        "Host=localhost;Database=test;Username=test;Password=test";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", TestConnectionString);
    }
}
