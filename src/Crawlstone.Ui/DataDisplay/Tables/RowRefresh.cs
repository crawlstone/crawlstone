namespace Crawlstone.Ui.DataDisplay.Tables;

/// <summary>
/// How <see cref="ILiveRows{TItem}"/> bring rows someone already reads up to date.
/// </summary>
/// <param name="IdOf">A row's id, which never changes.</param>
/// <param name="ReadAsync">The rows of these ids as they are now; those that are gone are left out.</param>
public sealed record RowRefresh<TItem>(
    Func<TItem, Guid> IdOf,
    Func<IReadOnlyList<Guid>, CancellationToken, Task<IReadOnlyList<TItem>>> ReadAsync
);
