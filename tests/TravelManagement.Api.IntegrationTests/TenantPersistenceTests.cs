using Microsoft.EntityFrameworkCore;
using TravelManagement.Domain.Tenants;

namespace TravelManagement.Api.IntegrationTests;

public sealed class TenantPersistenceTests(ApiFactory factory) : DatabaseTest(factory)
{
    [Fact]
    public async Task Tenant_can_be_saved_and_read_back()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var tenant = new Tenant("ABC Travels", "abc-travels", "LKR", "Asia/Colombo");

        await WithDbAsync(context =>
        {
            context.Tenants.Add(tenant);
            return context.SaveChangesAsync(cancellationToken);
        });

        // A second context, so the values come from the database and not from memory.
        var saved = await WithDbAsync(context =>
            context.Tenants.SingleAsync(t => t.Id == tenant.Id, cancellationToken));

        saved.ShouldNotBeSameAs(tenant);
        saved.Name.ShouldBe("ABC Travels");
        saved.Slug.ShouldBe("abc-travels");
        saved.Status.ShouldBe(TenantStatus.Trial);
        saved.Plan.ShouldBe(TenantPlan.Free);
        saved.DefaultCurrency.ShouldBe("LKR");
        saved.TimeZone.ShouldBe("Asia/Colombo");
        saved.Settings.ShouldBe("{}");
    }

    // Runs twice. The second run fails if the first run's row is still there.
    [Theory]
    [InlineData("first run")]
    [InlineData("second run")]
    public async Task Each_test_starts_with_an_empty_database(string name)
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var count = await WithDbAsync(context => context.Tenants.CountAsync(cancellationToken));
        count.ShouldBe(0);

        await WithDbAsync(context =>
        {
            context.Tenants.Add(new Tenant(name, "same-slug", "LKR", "Asia/Colombo"));
            return context.SaveChangesAsync(cancellationToken);
        });
    }
}
