using Crawlstone.Engine.Activity.Log;

namespace Crawlstone.Engine.Activity.Queries;

/// <summary>
/// The rows the log page shows at the top of the log.
/// </summary>
/// <param name="From">When the oldest of them began while older ones follow, otherwise <c>null</c>.</param>
/// <param name="Ids">The ids of the rows.</param>
public sealed record ShownRows(DateTimeOffset? From, IReadOnlyList<Guid> Ids)
{
    public static ShownRows Of(IReadOnlyList<RequestRecord> records, bool olderFollow) =>
        new(
            olderFollow ? records[^1].At : null,
            [.. records.Select(record => record.Id)]);
}
