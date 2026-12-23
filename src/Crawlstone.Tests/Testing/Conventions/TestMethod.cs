namespace Crawlstone.Tests.Testing.Conventions;

// A [Fact] or [Theory] as the sources declare it, File is its path from the repository root
public sealed record TestMethod(
    string File,
    int Line,
    string Namespace,
    string Class,
    string Name
);
