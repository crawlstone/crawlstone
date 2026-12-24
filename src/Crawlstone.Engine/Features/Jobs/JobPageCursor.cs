namespace Crawlstone.Engine.Features.Jobs;

/// <summary>
/// Between the cursors of a job's completed pages and their places, for an API that counts instead: behind the cursor
/// at a place are all but that many.
/// </summary>
public static class JobPageCursor
{
    /// <summary>The cursor behind the completed page at this place, from 1.</summary>
    public static string After(int place) => ListRules.CursorOf(place);

    /// <summary>The place of the last page before the cursor.</summary>
    public static int PlaceOf(string cursor) => ListRules.PlaceOf(cursor)!.Value;
}
