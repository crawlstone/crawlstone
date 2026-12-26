namespace Crawlstone.Engine.Features.Content.Markdown;

/// <summary>
/// The columns a table cell takes.
/// </summary>
/// <param name="Start">First column, from 0.</param>
/// <param name="End">Column after the last one.</param>
public sealed record ColumnSpan(int Start, int End);
