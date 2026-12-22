namespace Flint.Features.Jobs;

/// <summary>Between the cursors of a job's pages and places in it, for an API that counts instead.</summary>
public static class JobPageCursor
{
    /// <summary>The cursor behind the page at this place in the order of discovery, from 1.</summary>
    public static string After(int place) => ListRules.CursorOf(place);

    /// <summary>The place of the last page before the cursor.</summary>
    public static int PlaceOf(string cursor) => ListRules.OrdinalOf(cursor)!.Value;
}
