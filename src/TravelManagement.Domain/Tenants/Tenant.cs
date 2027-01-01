using TravelManagement.Domain.Common;

namespace TravelManagement.Domain.Tenants;

public sealed class Tenant : Entity, IAuditable, ISoftDeletable
{
    public const int NameMaxLength = 200;
    public const int SlugMaxLength = 63;
    public const int CurrencyLength = 3;
    public const int TimeZoneMaxLength = 64;

    public Tenant(string name, string slug, string defaultCurrency, string timeZone)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);
        ArgumentException.ThrowIfNullOrWhiteSpace(defaultCurrency);
        ArgumentException.ThrowIfNullOrWhiteSpace(timeZone);

        Name = name.Trim();
        Slug = slug.Trim().ToLowerInvariant();
        DefaultCurrency = defaultCurrency.Trim().ToUpperInvariant();
        TimeZone = timeZone.Trim();
    }

    public string Name { get; private set; }
    public TenantStatus Status { get; private set; } = TenantStatus.Trial;
    public string Slug { get; private set; }
    public TenantPlan Plan { get; private set; } = TenantPlan.Free;
    public string DefaultCurrency { get; private set; }
    public string TimeZone { get; private set; }
    public string Settings { get; private set; } = "{ }";
    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
}
