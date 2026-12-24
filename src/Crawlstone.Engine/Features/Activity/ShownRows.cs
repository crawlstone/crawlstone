namespace Crawlstone.Engine.Features.Activity;

/// <summary>The rows at the top of the log: their ids, and the start of the oldest while older ones follow.</summary>
public sealed record ShownRows(DateTimeOffset? From, IReadOnlyList<Guid> Ids)
{
    public static ShownRows Of(IReadOnlyList<RequestRecord> records, bool olderFollow) =>
        new(
            olderFollow ? records[^1].At : null,
            [.. records.Select(record => record.Id)]);
}
