using System.Net;
using System.Net.Http.Json;

namespace TravelManagement.Api.IntegrationTests;

public sealed class SystemInfoEndpointTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private sealed record SystemInfoResponse(string Name, string Version, string Environment);

    [Fact]
    public async Task System_info_returns_name_version_and_environment()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/api/v1/system/info", UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<SystemInfoResponse>(TestContext.Current.CancellationToken);
        body.ShouldNotBeNull();
        body.Name.ShouldBe("Travel Management API");
        body.Version.ShouldNotBeNullOrWhiteSpace();
        body.Environment.ShouldBe("Development");
    }
}
