using System.Globalization;
using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.ApiKeys;

namespace Crawlstone.Features.ApiKeys.Pages;

/// <summary>What the page says of a key.</summary>
internal static class KeyWords
{
    /// <summary>The key as it can be told from the others: its prefix and last four characters.</summary>
    public static string EndingOf(ApiKey key) => $"{ApiKeySecret.Prefix}…{key.LastFour}";

    public static string LimitOf(int? limit, int byDefault) =>
        limit is { } own
            ? PerMinute(own)
            : $"{PerMinute(byDefault)} (default)";

    /// <summary>The limit under a column that names the unit.</summary>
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
