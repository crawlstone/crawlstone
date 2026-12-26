using Crawlstone.Engine.Fetch.Results;

namespace Crawlstone.Engine.Fetch.Visits;

internal sealed record PerformedActions(ActionResults Results, IReadOnlyList<string> Warnings);
