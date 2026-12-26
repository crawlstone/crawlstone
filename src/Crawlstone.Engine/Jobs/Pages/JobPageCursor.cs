using Crawlstone.Engine.Jobs.Requests;

namespace Crawlstone.Engine.Jobs.Pages;

/// <summary>
/// Converts between cursors and places in the list of completed pages, for an API that counts them.
/// </summary>
public static class JobPageCursor
{
    /// <summary>
    /// The cursor behind the completed page at this place, counted from 1.
    /// </summary>
    public static string After(int place) => ListRules.CursorOf(place);

    /// <summary>
    /// The place of the last completed page before the cursor.
    /// </summary>
    public static int PlaceOf(string cursor) => ListRules.PlaceOf(cursor)!.Value;
}
