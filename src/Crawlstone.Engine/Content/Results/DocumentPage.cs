namespace Crawlstone.Engine.Content.Results;

/// <summary>
/// One page of a PDF.
/// </summary>
/// <param name="PageNumber">Its place in the file, from 1.</param>
/// <param name="Markdown">Its content as markdown, empty when it has no text.</param>
public sealed record DocumentPage(int PageNumber, string Markdown);
