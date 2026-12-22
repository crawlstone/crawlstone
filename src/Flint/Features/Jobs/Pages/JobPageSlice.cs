namespace Flint.Features.Jobs.Pages;

/// <summary>Some of a job's pages in order of discovery, and the ordinal to read on after, null at the end.</summary>
public sealed record JobPageSlice(IReadOnlyList<JobPageRow> Pages, int? Next);
