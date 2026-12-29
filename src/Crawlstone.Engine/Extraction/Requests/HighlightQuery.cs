namespace Crawlstone.Engine.Extraction.Requests;

/// <summary>
/// Which passages of a page a caller wants.
/// </summary>
/// <param name="Query">What the passages are about.</param>
/// <param name="MaxCharacters">The most characters of all passages together, <c>null</c> for no limit.</param>
public sealed record HighlightQuery(string Query, int? MaxCharacters);
