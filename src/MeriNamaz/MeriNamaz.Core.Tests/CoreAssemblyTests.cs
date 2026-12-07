using System.Reflection;

namespace MeriNamaz.Core.Tests;

public class CoreAssemblyTests
{
    private static readonly Assembly Core = typeof(CoreAssembly).Assembly;

    [Fact]
    public void Core_assembly_loads()
    {
        Assert.Equal(CoreAssembly.Name, Core.GetName().Name);
    }

    /// <summary>
    /// Core must stay pure .NET so it can be tested on the Mac without Android.
    /// This fails if anyone adds a reference to Mono.Android or any Android/Java binding.
    /// </summary>
    [Fact]
    public void Core_has_no_android_references()
    {
        var androidRefs = Core.GetReferencedAssemblies()
            .Select(a => a.Name ?? "")
            .Where(n => n.StartsWith("Mono.Android", StringComparison.Ordinal)
                     || n.StartsWith("Java.", StringComparison.Ordinal)
                     || n.StartsWith("Xamarin.", StringComparison.Ordinal)
                     || n.StartsWith("Microsoft.Maui", StringComparison.Ordinal))
            .ToList();

        Assert.Empty(androidRefs);
    }
}
