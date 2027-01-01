using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using TravelManagement.Domain.Tenants;
using TravelManagement.Infrastructure.Persistence;

namespace TravelManagement.Infrastructure.UnitTests.Persistence;

public sealed class TenantModelTests
{
    [Fact]
    public void Tenant_maps_to_the_tenants_table()
    {
        using var context = CreateContext();
        var tenant = context.Model.FindEntityType(typeof(Tenant)).ShouldNotBeNull();

        tenant.GetTableName().ShouldBe("tenants");
    }

    [Fact]
    public void Tenant_columns_use_snake_case()
    {
        using var context = CreateContext();
        var tenant = context.Model.FindEntityType(typeof(Tenant)).ShouldNotBeNull();

        var columns = tenant.GetProperties().Select(property => property.GetColumnName());

        columns.ShouldBe(
            [
                "id", "name", "slug", "status", "plan", "default_currency", "time_zone", "settings",
                "created_at", "created_by", "updated_at", "updated_by", "is_deleted", "deleted_at", "xmin",
            ],
            ignoreOrder: true);
    }

    [Fact]
    public void Slug_has_a_unique_index()
    {
        using var context = CreateContext();
        var tenant = context.Model.FindEntityType(typeof(Tenant)).ShouldNotBeNull();
        var slug = tenant.FindProperty(nameof(Tenant.Slug)).ShouldNotBeNull();

        tenant.FindIndex(slug).ShouldNotBeNull().IsUnique.ShouldBeTrue();
    }

    [Fact]
    public void Id_is_generated_by_the_app_and_xmin_is_the_concurrency_token()
    {
        using var context = CreateContext();
        var tenant = context.Model.FindEntityType(typeof(Tenant)).ShouldNotBeNull();

        tenant.FindProperty(nameof(Tenant.Id)).ShouldNotBeNull()
            .ValueGenerated.ShouldBe(ValueGenerated.Never);
        tenant.GetProperties().Single(property => property.IsConcurrencyToken)
            .GetColumnName().ShouldBe("xmin");
    }

    // Building the model never opens a connection, so the values are dummies.
    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>();
        options.UseAppDatabase("Host=localhost;Database=test;Username=test;Password=test");
        return new AppDbContext(options.Options);
    }
}
