using System.Net;

namespace TravelManagement.Api.IntegrationTests;

public sealed class HealthEndpointTests(ApiFactory factory)
{
    [Fact]
    public async Task Live_returns_healthy_without_touching_the_database()
    {
        // Liveness runs no checks, so it passes even when the database is down.
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/health/live", UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        body.ShouldBe("Healthy");
    }

    [Fact]
    public async Task Ready_returns_healthy_when_the_database_is_up()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/health/ready", UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        body.ShouldBe("Healthy");
    }
}
