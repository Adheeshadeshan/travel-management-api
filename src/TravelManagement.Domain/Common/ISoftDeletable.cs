namespace TravelManagement.Domain.Common;

/// <summary>Deleting this entity hides the row instead of removing it.</summary>
public interface ISoftDeletable
{
    bool IsDeleted { get; }

    DateTimeOffset? DeletedAt { get; }
}
