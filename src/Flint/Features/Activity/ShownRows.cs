namespace Flint.Features.Activity;

/// <summary>The rows at the top of the log: their ids, and the start of the oldest while older ones follow.</summary>
public record ShownRows(DateTimeOffset? From, IReadOnlyList<Guid> Ids)
{
    /// <summary>Those of a first page, null when it holds no row.</summary>
    public static ShownRows? Of(RequestSlice slice) =>
        slice.Records is [.., var oldest]
            ? new ShownRows(
                slice.NextCursor is null ? null : oldest.At,
                [.. slice.Records.Select(record => record.Id)])
            : null;
}
