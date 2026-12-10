using TravelManagement.Domain.Common;

namespace TravelManagement.Domain.UnitTests;

public sealed class ArchitectureTests
{
    [Fact]
    public void Domain_depends_only_on_the_dotnet_base_libraries()
    {
        var references = typeof(Entity).Assembly
            .GetReferencedAssemblies()
            .Select(a => a.Name!)
            .ToList();

        references.ShouldAllBe(name =>
            name == "netstandard" ||
            name == "mscorlib" ||
            name.StartsWith("System", StringComparison.Ordinal));
    }
}
