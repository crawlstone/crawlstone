namespace Crawlstone.Features.Jobs.Pages;

/// <summary>A part of the list, and where the next one starts. `Total` comes with the first part alone.</summary>
public sealed record JobRowSlice(IReadOnlyList<JobRow> Rows, string? NextCursor, int? Total = null);
