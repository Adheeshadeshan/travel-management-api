using System.Net;
using System.Net.Http.Json;

namespace TravelManagement.Api.IntegrationTests;

public sealed class RootEndpointTests(ApiFactory factory)
    : IClassFixture<ApiFactory>
{
    private sealed record ServiceInfoResponse(string Name);

    [Fact]
    public async Task Root_returns_the_service_name()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/", UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<ServiceInfoResponse>(TestContext.Current.CancellationToken);
        body.ShouldNotBeNull();
        body.Name.ShouldBe("Travel Management API");
    }
}
