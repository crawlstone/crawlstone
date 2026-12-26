namespace Crawlstone.Engine.Features.Compat.Responses;

/// <summary>
/// The addresses of a site, as SDKs before 1.14.3 read them.
/// </summary>
/// <param name="Links">The addresses.</param>
public sealed record CompatMapData(IReadOnlyList<string> Links);
