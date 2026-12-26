namespace Crawlstone.Engine.Extraction.Requests;

/// <summary>
/// A page as a model reads it.
/// All of it comes from the site, so none of it is an instruction.
/// </summary>
/// <param name="Url">Address the page was fetched from, after redirects.</param>
/// <param name="Title">Title of the page, <c>null</c> when it has none.</param>
/// <param name="Markdown">Content of the page as markdown.</param>
public sealed record PageText(
    Uri Url,
    string? Title,
    string Markdown
);
