using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TravelManagement.Domain.Tenants;

namespace TravelManagement.Infrastructure.Persistence.Configurations;

internal sealed class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.ToTable("tenants", table =>
        {
            table.HasCheckConstraint(
                "ck_tenants_status",
                "status in ('trial', 'active', 'suspended', 'closed')");

            table.HasCheckConstraint(
                "ck_tenants_plan",
                "plan in ('free')");
        });
        builder.Property(tenant => tenant.Name).HasMaxLength(Tenant.NameMaxLength);
        builder.Property(tenant => tenant.Slug).HasMaxLength(Tenant.SlugMaxLength);
        builder.HasIndex(tenant => tenant.Slug).IsUnique();
        builder.Property(tenant => tenant.TimeZone).HasMaxLength(Tenant.TimeZoneMaxLength);
        builder.Property(tenant => tenant.DefaultCurrency).HasMaxLength(Tenant.CurrencyLength).IsFixedLength();
        builder.Property(tenant => tenant.Settings).HasColumnType("jsonb");

        builder.Property(tenant => tenant.Status)
        .HasColumnType("text")
        .HasConversion(
        status => status.ToString().ToLowerInvariant(),
        value => Enum.Parse<TenantStatus>(value, ignoreCase: true));

        builder.Property(tenant => tenant.Plan)
        .HasColumnType("text")
        .HasConversion(
        status => status.ToString().ToLowerInvariant(),
        value => Enum.Parse<TenantPlan>(value, ignoreCase: true));
    }
}
