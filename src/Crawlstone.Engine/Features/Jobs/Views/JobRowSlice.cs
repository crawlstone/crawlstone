namespace Crawlstone.Engine.Features.Jobs.Views;

/// <summary>
/// A part of the list of jobs.
/// </summary>
/// <param name="Rows">The jobs of this part.</param>
/// <param name="NextCursor">The cursor of the next part, <c>null</c> at the end.</param>
/// <param name="Total">How many jobs match the filter, only with the first part.</param>
public sealed record JobRowSlice(IReadOnlyList<JobRow> Rows, string? NextCursor, int? Total = null);
