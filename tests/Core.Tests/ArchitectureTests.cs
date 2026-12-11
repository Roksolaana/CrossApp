using System.Reflection;
using Core.Domain;

namespace Core.Tests;

// Тест-«вартовий»: падає, якщо Core почне посилатися на інфраструктуру чи веб.
public sealed class ArchitectureTests
{
    private static readonly Assembly CoreAssembly = typeof(Product).Assembly;

    [Theory]
    [InlineData("Microsoft.EntityFrameworkCore")]
    [InlineData("Microsoft.Data.Sqlite")]
    [InlineData("Microsoft.AspNetCore")]
    [InlineData("Infrastructure")]
    [InlineData("Api")]
    [InlineData("Web")]
    public void Core_does_not_reference_outer_layers(string forbidden)
    {
        var references = CoreAssembly.GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .ToList();

        Assert.DoesNotContain(references, name =>
            name == forbidden || name.StartsWith(forbidden + ".", StringComparison.Ordinal));
    }
}
