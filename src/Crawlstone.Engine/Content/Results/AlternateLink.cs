namespace Crawlstone.Engine.Content.Results;

/// <summary>
/// Another version of a page that the page names itself, as in another language or as a feed.
/// </summary>
/// <param name="Href">Its address.</param>
/// <param name="Hreflang">Its language, <c>null</c> when the page tells none.</param>
/// <param name="Type">Its content type, <c>null</c> when the page tells none.</param>
/// <param name="Title">Its title, <c>null</c> when the page tells none.</param>
public sealed record AlternateLink(string Href, string? Hreflang, string? Type, string? Title);
