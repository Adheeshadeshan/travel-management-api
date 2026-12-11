namespace TravelManagement.Domain.Common;

/// <summary>
/// Base class for all domain entities.
/// Identifiers are UUID version 7: time-ordered (index-friendly) and generated
/// in the application, so an entity has its ID before it is saved.
/// </summary>
public abstract class Entity
{
    protected Entity()
        : this(Guid.CreateVersion7())
    {
    }

    protected Entity(Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("An entity ID cannot be empty.", nameof(id));
        }

        Id = id;
    }

    public Guid Id { get; private init; }
}
