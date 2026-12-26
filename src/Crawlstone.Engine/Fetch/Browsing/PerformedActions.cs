using Crawlstone.Engine.Fetch.Results;

namespace Crawlstone.Engine.Fetch.Browsing;

internal sealed record PerformedActions(ActionResults Results, IReadOnlyList<string> Warnings);
