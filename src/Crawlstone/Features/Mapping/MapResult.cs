namespace Crawlstone.Features.Mapping;

public sealed record MapResult(IReadOnlyList<MapLink> Links, IReadOnlyList<string> Warnings);
