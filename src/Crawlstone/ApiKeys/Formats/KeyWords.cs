using System.Globalization;
using Crawlstone.Engine.ApiKeys.Projections;
using Crawlstone.Engine.ApiKeys.Secrets;

namespace Crawlstone.ApiKeys.Formats;

// What the page says of a key
internal static class KeyWords
{
    // The key as it can be told from the others: its prefix and last four characters
    public static string EndingOf(ApiKey key) => $"{ApiKeySecret.Prefix}…{key.LastFour}";

    public static string LimitOf(int? limit, int byDefault) =>
        limit is { } own
            ? PerMinute(own)
            : $"{PerMinute(byDefault)} (default)";

    // The limit under a column that names the unit
    public static string LimitCellOf(int? limit, int byDefault) =>
        limit is { } own
            ? own.ToString("N0", CultureInfo.CurrentCulture)
            : $"{byDefault.ToString("N0", CultureInfo.CurrentCulture)} (default)";

    public static string PerMinute(int requests) =>
        $"{requests.ToString("N0", CultureInfo.CurrentCulture)} per minute";

    public static bool HasOldKeyAt(ApiKey key, DateTimeOffset now) =>
        key.PreviousHash is not null && key.PreviousExpiresAt > now && key.IsActiveAt(now);

    public static string MomentOf(DateTimeOffset at, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTime(at, zone).ToString("d MMM yyyy, HH:mm", CultureInfo.CurrentCulture);
}
