using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace TravelManagement.Application.UnitTests;

public sealed class DependencyInjectionTests
{
    [Fact]
    public void AddApplication_returns_the_same_collection_for_chaining()
    {
        var services = Substitute.For<IServiceCollection>();

        var result = services.AddApplication();

        result.ShouldBeSameAs(services);
    }

    [Fact]
    public void AddApplication_rejects_null()
    {
        Should.Throw<ArgumentNullException>(() => DependencyInjection.AddApplication(null!));
    }
}
