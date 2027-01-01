using Microsoft.EntityFrameworkCore;
using TravelManagement.Domain.Tenants;

namespace TravelManagement.Api.IntegrationTests;

public sealed class AuditingTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static readonly DateTimeOffset Later = TestClock.Start.AddHours(1);

    [Fact]
    public async Task Creating_sets_created_fields()
    {
        var userId = Guid.CreateVersion7();
        Factory.CurrentUser.UserId = userId;

        var id = await AddTenantAsync();

        var tenant = await FindTenantAsync(id);
        tenant.CreatedAt.ShouldBe(TestClock.Start);
        tenant.CreatedBy.ShouldBe(userId);
        tenant.UpdatedAt.ShouldBeNull();
        tenant.UpdatedBy.ShouldBeNull();
    }

    [Fact]
    public async Task Creating_without_a_user_leaves_created_by_empty()
    {
        var id = await AddTenantAsync();

        var tenant = await FindTenantAsync(id);
        tenant.CreatedAt.ShouldBe(TestClock.Start);
        tenant.CreatedBy.ShouldBeNull();
    }

    [Fact]
    public async Task Updating_sets_updated_fields_and_keeps_created_fields()
    {
        var creatorId = Guid.CreateVersion7();
        var editorId = Guid.CreateVersion7();
        Factory.CurrentUser.UserId = creatorId;
        var id = await AddTenantAsync();

        Factory.CurrentUser.UserId = editorId;
        Factory.Clock.Now = Later;
        await WithDbAsync(async context =>
        {
            var tenant = await context.Tenants.SingleAsync(t => t.Id == id, CancellationToken);
            context.Entry(tenant).Property(t => t.Name).CurrentValue = "New name";
            return await context.SaveChangesAsync(CancellationToken);
        });

        var updated = await FindTenantAsync(id);
        updated.Name.ShouldBe("New name");
        updated.UpdatedAt.ShouldBe(Later);
        updated.UpdatedBy.ShouldBe(editorId);
        updated.CreatedAt.ShouldBe(TestClock.Start);
        updated.CreatedBy.ShouldBe(creatorId);
    }

    [Fact]
    public async Task Deleting_keeps_the_row_but_hides_it()
    {
        var id = await AddTenantAsync();

        Factory.Clock.Now = Later;
        await WithDbAsync(async context =>
        {
            context.Tenants.Remove(await context.Tenants.SingleAsync(t => t.Id == id, CancellationToken));
            return await context.SaveChangesAsync(CancellationToken);
        });

        var visible = await WithDbAsync(context => context.Tenants.CountAsync(CancellationToken));
        visible.ShouldBe(0);

        var deleted = await FindTenantAsync(id);
        deleted.IsDeleted.ShouldBeTrue();
        deleted.DeletedAt.ShouldBe(Later);
        deleted.Name.ShouldBe("ABC Travels");
    }

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    private async Task<Guid> AddTenantAsync()
    {
        var tenant = new Tenant("ABC Travels", "abc-travels", "LKR", "Asia/Colombo");
        await WithDbAsync(context =>
        {
            context.Tenants.Add(tenant);
            return context.SaveChangesAsync(CancellationToken);
        });
        return tenant.Id;
    }

    // Finds the row even if it is soft-deleted.
    private Task<Tenant> FindTenantAsync(Guid id) =>
        WithDbAsync(context => context.Tenants
            .IgnoreQueryFilters()
            .SingleAsync(t => t.Id == id, CancellationToken));
}
