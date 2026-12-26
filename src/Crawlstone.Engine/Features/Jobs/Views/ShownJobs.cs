namespace Crawlstone.Engine.Features.Jobs.Views;

/// <summary>
/// The rows at the top of the list of jobs that a reader has.
/// </summary>
/// <param name="From">The oldest shown job while older ones follow, <c>null</c> when none do.</param>
/// <param name="Ids">The shown jobs.</param>
public sealed record ShownJobs(Guid? From, IReadOnlyList<Guid> Ids)
{
    /// <summary>
    /// What a reader has who sees these rows.
    /// </summary>
    public static ShownJobs Of(IReadOnlyList<JobRow> rows, bool olderFollow) =>
        new(
            olderFollow ? rows[^1].Id : null,
            [.. rows.Select(row => row.Id)]);
}
