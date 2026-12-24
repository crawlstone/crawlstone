namespace Crawlstone.Engine.Features.Jobs.Views;

/// <summary>What of a job's pages a reader has: those of the first page, and how far they have read.</summary>
/// <param name="UpTo">The last ordinal of the first page, null when it held all there were.</param>
/// <param name="ReadEnd">The last ordinal once the reader got to the end, null until then.</param>
public sealed record ShownPages(IReadOnlyList<Guid> Ids, int? UpTo, int? ReadEnd);
