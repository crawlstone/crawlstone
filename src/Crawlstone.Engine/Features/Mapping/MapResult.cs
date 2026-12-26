namespace Crawlstone.Engine.Features.Mapping;

/// <summary>
/// The answer to a map request.
/// </summary>
/// <param name="Links">The pages found, at most the requested limit; those that fit the search come first.</param>
/// <param name="Warnings">Sentences for the caller about pages that may be missing.</param>
public sealed record MapResult(IReadOnlyList<MapLink> Links, IReadOnlyList<string> Warnings);
