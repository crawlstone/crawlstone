namespace Crawlstone.Engine.Features.Jobs.Views;

/// <summary>
/// A part of a job's pages in order of discovery.
/// </summary>
/// <param name="Pages">The pages of this part.</param>
/// <param name="Next">The ordinal to read on after, <c>null</c> at the end.</param>
/// <param name="Total">How many pages there are, only with the first part.</param>
public sealed record JobPageSlice(IReadOnlyList<JobPageRow> Pages, int? Next, int? Total = null);
