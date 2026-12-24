namespace Crawlstone.Engine.Features.Extraction;

public sealed record PageSummary(
    string Text,
    ModelUsage Usage,
    IReadOnlyList<string> Warnings
);
