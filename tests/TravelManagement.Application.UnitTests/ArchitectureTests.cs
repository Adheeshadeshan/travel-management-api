namespace TravelManagement.Application.UnitTests;

public sealed class ArchitectureTests
{
    [Fact]
    public void Application_does_not_depend_on_infrastructure_or_web_frameworks()
    {
        var references = typeof(DependencyInjection).Assembly
            .GetReferencedAssemblies()
            .Select(a => a.Name!)
            .ToList();

        references.ShouldNotContain("TravelManagement.Infrastructure");
        references.ShouldNotContain("TravelManagement.Api");
        references.ShouldNotContain(name => name.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
        references.ShouldNotContain(name => name.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal));
    }
}
