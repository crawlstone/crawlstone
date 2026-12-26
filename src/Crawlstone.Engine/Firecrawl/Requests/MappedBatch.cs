using Crawlstone.Engine.Jobs.Requests;

namespace Crawlstone.Engine.Firecrawl.Requests;

// <c>AppendTo</c> is the batch that gets the addresses instead of a new one; <c>Warnings</c> tells what was lost
internal sealed record MappedBatch(BatchRequest Request, Guid? AppendTo, IReadOnlyList<string> Warnings);
