using Flint.Features.Jobs;

namespace Flint.Features.Compat.Requests;

/// <summary>
/// Firecrawl's batch as Flint's own, the batch that gets its addresses in place of a new one, and what was lost on the
/// way.
/// </summary>
internal sealed record MappedBatch(BatchRequest Request, Guid? AppendTo, IReadOnlyList<string> Warnings);
