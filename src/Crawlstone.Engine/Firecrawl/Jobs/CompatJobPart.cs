using Crawlstone.Engine.Jobs.ValueObjects;

namespace Crawlstone.Engine.Firecrawl.Jobs;

/// <summary>
/// A job with its documents after the first ones, which the caller has already.
/// </summary>
public sealed record CompatJobPart(JobKind Kind, Guid Id, int Skip);
