namespace Crawlstone.Engine.Features.Jobs.Views;

/// <summary>The rows at the top of the list: their ids, and the oldest of them while older ones follow.</summary>
public sealed record ShownJobs(Guid? From, IReadOnlyList<Guid> Ids)
{
    public static ShownJobs Of(IReadOnlyList<JobRow> rows, bool olderFollow) =>
        new(
            olderFollow ? rows[^1].Id : null,
            [.. rows.Select(row => row.Id)]);
}
