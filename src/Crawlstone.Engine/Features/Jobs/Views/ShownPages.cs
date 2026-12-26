namespace Crawlstone.Engine.Features.Jobs.Views;

/// <summary>
/// What a reader has of a job's pages: those of the first part, and how far they have read.
/// </summary>
/// <param name="Ids">The pages of the first part.</param>
/// <param name="UpTo">The last ordinal of the first part, <c>null</c> when it held all there were.</param>
/// <param name="ReadEnd">The last ordinal once the reader got to the end, <c>null</c> until then.</param>
public sealed record ShownPages(IReadOnlyList<Guid> Ids, int? UpTo, int? ReadEnd);
