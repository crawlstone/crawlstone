namespace Crawlstone.Features.Fetching.Browsing;

internal sealed record PerformedActions(ActionResults Results, IReadOnlyList<string> Warnings);
