using Crawlstone.Engine.Fetch;

namespace Crawlstone.Engine.Search.Pipeline;

// What all sources of one search share: its time and its paid calls
internal sealed record SearchLimits(Deadline Deadline, PaidCalls PaidCalls);
