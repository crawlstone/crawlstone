namespace Crawlstone.Engine.Features.Jobs;

/// <summary>A job that was started.</summary>
public sealed record JobReference(
    Guid Id,
    JobKind Kind,
    JobStatus Status,
    Uri? Url,
    IReadOnlyList<string> InvalidUrls);
