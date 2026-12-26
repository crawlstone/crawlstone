namespace Crawlstone.Engine.Firecrawl.Requests;

internal sealed record CompatLocation(string? Country, IReadOnlyList<string>? Languages);
