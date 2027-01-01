namespace TravelManagement.Application.Abstractions;

/// <summary>The signed-in user, if there is one.</summary>
public interface ICurrentUser
{
    Guid? UserId { get; }
}
