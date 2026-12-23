namespace Crawlstone.Tests.Conventions.Support;

public sealed record SourceSignature(
    int Number,
    string Name,
    bool IsStatic,
    bool IsPartial,
    IReadOnlyList<string> Parameters
);
