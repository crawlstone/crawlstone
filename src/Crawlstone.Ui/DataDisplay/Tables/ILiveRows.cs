namespace Crawlstone.Ui.DataDisplay.Tables;

/// <summary>
/// What a <see cref="DataTable{TItem}"/> needs of rows that change while someone reads them.
/// Whoever hears of the changes implements it and calls back the table that shows the rows.
/// </summary>
public interface ILiveRows<TItem>
{
    /// <summary>
    /// How rows already on screen are read again, <c>null</c> when they stay as they were loaded.
    /// </summary>
    RowRefresh<TItem>? Refresh { get; }

    /// <summary>
    /// Counts the changes of the rows; a row loaded at a lower number may be old.
    /// </summary>
    long Version { get; }

    /// <summary>
    /// Reads the rows on screen again; the table sets it, and it is <c>null</c> while no table shows these rows.
    /// </summary>
    Func<CancellationToken, Task>? RefreshShown { get; set; }

    /// <summary>
    /// Tells the table how many rows the source holds by now.
    /// The table sets it, and it is <c>null</c> while no table shows these rows.
    /// </summary>
    Func<int, Task>? GrowShown { get; set; }

    /// <summary>
    /// Asks for a refresh of the rows on screen; the table calls it when some of them may be old.
    /// </summary>
    void RequestRefresh();
}
