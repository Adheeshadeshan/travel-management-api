using TravelManagement.Application.Abstractions;

namespace TravelManagement.Api.IntegrationTests;

/// <summary>Lets a test choose who is signed in.</summary>
public sealed class TestCurrentUser : ICurrentUser
{
    public Guid? UserId { get; set; }
}
