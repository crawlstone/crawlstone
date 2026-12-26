namespace Crawlstone.Engine.Features.Content;

/// <summary>
/// A link of a page.
/// </summary>
/// <param name="Url">Absolute address the link leads to.</param>
/// <param name="Text">Label of the link, <c>null</c> when it has none.</param>
public sealed record PageLink(string Url, string? Text);
