using System.Reflection;

namespace Crawlstone.Ui.Tests.Testing;

public static class Repository
{
    // The project file passes the directory, since a deterministic build rewrites [CallerFilePath]
    public static string Directory { get; } = typeof(Repository).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>()
        .Single(attribute => attribute.Key == "RepositoryDirectory")
        .Value!;
}
