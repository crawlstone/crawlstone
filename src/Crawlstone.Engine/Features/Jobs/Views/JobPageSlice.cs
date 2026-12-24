namespace Crawlstone.Engine.Features.Jobs.Views;

/// <summary>
/// Some of a job's pages in order of discovery, and the ordinal to read on after, null at the end. `Total` comes
/// with the first part alone.
/// </summary>
public sealed record JobPageSlice(IReadOnlyList<JobPageRow> Pages, int? Next, int? Total = null);
