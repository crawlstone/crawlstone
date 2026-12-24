namespace Crawlstone.Engine.Features.Activity;

/// <summary>Some requests, the newest first, and where the next ones start; null after the last.</summary>
public sealed record RequestSlice(IReadOnlyList<RequestRecord> Records, string? NextCursor);
