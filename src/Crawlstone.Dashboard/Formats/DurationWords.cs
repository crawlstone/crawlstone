using System.Globalization;

namespace Crawlstone.Dashboard.Formats;

/// <summary>
/// Says how long something took, as a person says it.
/// </summary>
public static class DurationWords
{
    public static string Of(long milliseconds) => Of(TimeSpan.FromMilliseconds(milliseconds));

    public static string Of(TimeSpan duration)
    {
        if (duration < TimeSpan.FromSeconds(1)) return Words($"{Math.Max(duration.TotalMilliseconds, 0):0} ms");
        if (duration < TimeSpan.FromSeconds(9.95)) return Words($"{duration.TotalSeconds:0.#} s");

        var seconds = (long)Math.Round(duration.TotalSeconds, MidpointRounding.AwayFromZero);
        if (seconds < 60) return Words($"{seconds} s");
        if (seconds < 3600) return Pair(seconds / 60, "min", seconds % 60, "s");

        var minutes = (seconds + 30) / 60;
        if (minutes < 1440) return Pair(minutes / 60, "h", minutes % 60, "min");

        var hours = (minutes + 30) / 60;
        return Pair(hours / 24, "d", hours % 24, "h");
    }

    private static string Pair(long larger, string unit, long smaller, string smallerUnit) =>
        smaller == 0
            ? Words($"{larger} {unit}")
            : Words($"{larger} {unit} {smaller} {smallerUnit}");

    private static string Words(FormattableString text) => text.ToString(CultureInfo.CurrentCulture);
}
