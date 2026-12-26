using Crawlstone.Engine.Features.Jobs;

namespace Crawlstone.Engine.Features.Compat.Requests;

// <c>AppendTo</c> is the batch that gets the addresses instead of a new one; <c>Warnings</c> tells what was lost
internal sealed record MappedBatch(BatchRequest Request, Guid? AppendTo, IReadOnlyList<string> Warnings);
