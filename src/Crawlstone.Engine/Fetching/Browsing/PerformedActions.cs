namespace Crawlstone.Engine.Fetching.Browsing;

internal sealed record PerformedActions(ActionResults Results, IReadOnlyList<string> Warnings);
