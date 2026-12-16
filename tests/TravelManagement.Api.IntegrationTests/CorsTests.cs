namespace TravelManagement.Api.IntegrationTests;

public sealed class CorsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string AllowOriginHeader = "Access-Control-Allow-Origin";

    [Fact]
    public async Task Allowed_origin_gets_the_cors_header()
    {
        using var client = factory.CreateClient();

        using var response = await SendWithOriginAsync(client, "http://localhost:3000");

        response.Headers.TryGetValues(AllowOriginHeader, out var values).ShouldBeTrue();
        values.ShouldHaveSingleItem().ShouldBe("http://localhost:3000");
    }

    [Fact]
    public async Task Unknown_origin_gets_no_cors_header()
    {
        using var client = factory.CreateClient();

        using var response = await SendWithOriginAsync(client, "http://evil.example");

        response.Headers.Contains(AllowOriginHeader).ShouldBeFalse();
    }

    private static async Task<HttpResponseMessage> SendWithOriginAsync(HttpClient client, string origin)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("/api/v1/system/info", UriKind.Relative));
        request.Headers.Add("Origin", origin);

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
