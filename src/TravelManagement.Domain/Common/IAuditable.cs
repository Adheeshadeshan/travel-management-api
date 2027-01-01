namespace TravelManagement.Domain.Common;

/// <summary>Records who created and last changed an entity, and when. Filled in automatically on save.</summary>
public interface IAuditable
{
    DateTimeOffset CreatedAt { get; }

    Guid? CreatedBy { get; }

    DateTimeOffset? UpdatedAt { get; }

    Guid? UpdatedBy { get; }
}
