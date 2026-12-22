using System.Reflection;
using QuickBite.Application.Common;
using QuickBite.Domain.Common;

namespace QuickBite.UnitTests.Architecture;

/// <summary>
/// Clean Architecture rules checked by the build, not by memory: the inner layers must never
/// depend on EF Core or ASP.NET. If someone adds such a reference, these tests fail.
/// </summary>
public sealed class LayeringTests
{
    private static readonly Assembly DomainAssembly = typeof(Entity).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(IUnitOfWork).Assembly;

    [Fact]
    public void Domain_ReferencesNoOtherQuickBiteProjectOrFramework()
    {
        string[] references = DomainAssembly.GetReferencedAssemblies().Select(a => a.Name!).ToArray();

        Assert.DoesNotContain(references, r => r.StartsWith("QuickBite.", StringComparison.Ordinal));
        Assert.DoesNotContain(references, r => r.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal));
        Assert.DoesNotContain(references, r => r.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
    }

    [Fact]
    public void Application_DoesNotReferenceInfrastructureEfCoreOrAspNet()
    {
        string[] references = ApplicationAssembly.GetReferencedAssemblies().Select(a => a.Name!).ToArray();

        Assert.DoesNotContain("QuickBite.Infrastructure", references);
        Assert.DoesNotContain("QuickBite.Api", references);
        Assert.DoesNotContain(references, r => r.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal));
        Assert.DoesNotContain(references, r => r.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
    }

    [Fact]
    public void DomainEntities_HaveNoPublicSetters()
    {
        IEnumerable<string> publicSetters = DomainAssembly.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(Entity)))
            .SelectMany(t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.SetMethod?.IsPublic == true)
                .Select(p => $"{t.Name}.{p.Name}"));

        Assert.Empty(publicSetters);
    }
}
