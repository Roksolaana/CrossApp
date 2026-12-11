using System.Reflection;
using Infrastructure;

namespace Api.Tests;

// Тест-«вартовий»: Infrastructure залежить лише від Core і EF, але не від Api чи ASP.NET Core.
public sealed class ArchitectureTests
{
    private static readonly Assembly InfrastructureAssembly = typeof(EfCatalogStore).Assembly;

    [Theory]
    [InlineData("Microsoft.AspNetCore")]
    [InlineData("Api")]
    [InlineData("Web")]
    public void Infrastructure_does_not_reference_outer_layers(string forbidden)
    {
        var references = InfrastructureAssembly.GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .ToList();

        Assert.DoesNotContain(references, name =>
            name == forbidden || name.StartsWith(forbidden + ".", StringComparison.Ordinal));
    }

    [Fact]
    public void Infrastructure_references_core()
    {
        var references = InfrastructureAssembly.GetReferencedAssemblies().Select(a => a.Name);

        Assert.Contains("Core", references);
    }
}
