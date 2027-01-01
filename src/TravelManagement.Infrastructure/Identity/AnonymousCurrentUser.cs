using TravelManagement.Application.Abstractions;

namespace TravelManagement.Infrastructure.Identity;

/// <summary>Placeholder until sign-in exists: there is never a current user.</summary>
internal sealed class AnonymousCurrentUser : ICurrentUser
{
    public Guid? UserId => null;
}
