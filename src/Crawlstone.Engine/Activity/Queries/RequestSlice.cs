using Crawlstone.Engine.Activity.Log;

namespace Crawlstone.Engine.Activity.Queries;

/// <summary>
/// One load of rows from the request log.
/// </summary>
/// <param name="Records">The requests, the newest first.</param>
/// <param name="NextCursor">The cursor for the requests before these, <c>null</c> after the last.</param>
public sealed record RequestSlice(IReadOnlyList<RequestRecord> Records, string? NextCursor)
{
    /// <summary>
    /// The cursor for the requests before this one.
    /// </summary>
    public static string CursorAfter(RequestRecord record) => $"{record.At.UtcTicks}.{record.Id:N}";
}
