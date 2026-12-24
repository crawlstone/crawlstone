using System.Globalization;

namespace Crawlstone.Engine.Infrastructure.Hosting;

// How long a stopping host lets the requests and messages under way go on
public sealed class ShutdownOptions
{
    public const string Section = "Crawlstone:Shutdown";

    private const string GracePeriodKey = $"{Section}:{nameof(GracePeriod)}";

    private const string KilledAfterKey = $"{Section}:KilledAfterSeconds";

    private static readonly string[] Formats = [@"h\:mm\:ss", @"hh\:mm\:ss"];

    private static readonly TimeSpan LongestGracePeriod = TimeSpan.FromMinutes(10);

    // A little more than Unwinding and Rest
    private static readonly TimeSpan Margin = TimeSpan.FromSeconds(15);

    public TimeSpan GracePeriod { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>What was cut off at the end of the grace period gets this long to clean up behind itself.</summary>
    public static TimeSpan Unwinding { get; } = TimeSpan.FromSeconds(5);

    // For what stops after the work: Chrome, the last webhooks, the logs
    private static readonly TimeSpan Rest = TimeSpan.FromSeconds(7);

    /// <summary>The longest a stop may take, which `stop_grace_period` of the container has to exceed.</summary>
    public TimeSpan Limit => GracePeriod + Unwinding + Rest;

    /// <summary>Reads the settings, or throws with what to write. The binder would take `30` for 30 days.</summary>
    public static ShutdownOptions Read(IConfiguration configuration)
    {
        var options = new ShutdownOptions();
        var gracePeriod = configuration[GracePeriodKey];

        if (!string.IsNullOrWhiteSpace(gracePeriod))
        {
            options = new ShutdownOptions
            {
                GracePeriod = Parse(gracePeriod)
            };
        }

        CheckAgainstKill(options.GracePeriod, configuration[KilledAfterKey]);
        return options;
    }

    private static TimeSpan Parse(string text)
    {
        var isTime = TimeSpan.TryParseExact(text.Trim(), Formats, CultureInfo.InvariantCulture, out var time);
        if (isTime && time <= LongestGracePeriod) return time;

        throw new InvalidOperationException(
            $"{GracePeriodKey} is `{text}`. Write hours, minutes and seconds, such as 00:00:30 for 30 seconds, and "
            + $"{LongestGracePeriod:hh\\:mm\\:ss} at most");
    }

    // docker compose tells when it kills the container, since work beyond that is lost without a word
    private static void CheckAgainstKill(TimeSpan gracePeriod, string? killedAfter)
    {
        if (string.IsNullOrWhiteSpace(killedAfter)) return;

        if (!int.TryParse(killedAfter, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds))
        {
            throw new InvalidOperationException(
                $"{KilledAfterKey} is `{killedAfter}`. Write CRAWLSTONE_STOP_SECONDS as a number alone, such as 45");
        }

        if (gracePeriod + Margin <= TimeSpan.FromSeconds(seconds)) return;

        throw new InvalidOperationException(
            $"{GracePeriodKey} is {gracePeriod:hh\\:mm\\:ss}, but the container is killed after {seconds} seconds "
            + $"({KilledAfterKey}). Set CRAWLSTONE_STOP_SECONDS to {(gracePeriod + Margin).TotalSeconds:0} or more, or "
            + "shorten the grace period");
    }
}
