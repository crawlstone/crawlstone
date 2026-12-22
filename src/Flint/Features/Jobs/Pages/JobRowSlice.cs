namespace Flint.Features.Jobs.Pages;

/// <summary>A part of the list, and where the next one starts.</summary>
public sealed record JobRowSlice(IReadOnlyList<JobRow> Rows, string? NextCursor);
