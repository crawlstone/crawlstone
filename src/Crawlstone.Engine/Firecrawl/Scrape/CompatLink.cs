namespace Crawlstone.Engine.Firecrawl.Scrape;

/// <summary>
/// A link with its label.
/// </summary>
/// <param name="Url">The address the link leads to.</param>
/// <param name="Text">The label of the link, empty when it has none.</param>
public sealed record CompatLink(string Url, string Text);
