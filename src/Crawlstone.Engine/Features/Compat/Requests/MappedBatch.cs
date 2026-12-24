using Crawlstone.Engine.Features.Jobs;

namespace Crawlstone.Engine.Features.Compat.Requests;

/// <summary>
/// Firecrawl's batch as Crawlstone's own, the batch that gets its addresses in place of a new one, and what was lost on
/// the way.
/// </summary>
internal sealed record MappedBatch(BatchRequest Request, Guid? AppendTo, IReadOnlyList<string> Warnings);
