namespace Crawlstone.Components.Ui.DataDisplay;

/// <summary>
/// What a <see cref="DataTable{TItem}"/> needs of rows that change while someone reads them. Whoever hears of the
/// changes implements it and calls back the table that shows the rows.
/// </summary>
public interface ILiveRows<TItem>
{
    /// <summary>How rows already on screen are read again; null when they stay as they were loaded.</summary>
    RowRefresh<TItem>? Refresh { get; }

    /// <summary>How many updates came, so the table knows which of its rows may be old.</summary>
    long Version { get; }

    /// <summary>The table's part of a refresh, null while no table shows these rows.</summary>
    Func<CancellationToken, Task>? RefreshShown { get; set; }

    /// <summary>The table's part of a source that grew, given how many rows it holds by now.</summary>
    Func<int, Task>? GrowShown { get; set; }

    /// <summary>For the table, which found rows on screen that may be old.</summary>
    void RequestRefresh();
}
