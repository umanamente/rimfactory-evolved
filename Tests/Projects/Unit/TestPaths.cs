using System.Linq;
using System.Reflection;

namespace ProjectRimFactory.Tests;

internal static class TestPaths
{
    internal static string SourceRoot => typeof(TestPaths).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
        .Single(attribute => attribute.Key == "SourceRoot").Value;
}
