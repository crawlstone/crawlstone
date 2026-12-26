using System.Globalization;

namespace Crawlstone.Engine.Infrastructure.Hosting;

/// <summary>
/// How long a stopping host lets the requests and messages under way go on.
/// </summary>
public sealed class ShutdownOptions
{
    public const string Section = "Crawlstone:Shutdown";

    private const string GracePeriodKey = $"{Section}:{nameof(GracePeriod)}";

    private const string KilledAfterKey = $"{Section}:KilledAfterSeconds";

    private static readonly string[] Formats = [@"h\:mm\:ss", @"hh\:mm\:ss"];

    private static readonly TimeSpan LongestGracePeriod = TimeSpan.FromMinutes(10);

    // A little more than Unwinding and Rest
    private static readonly TimeSpan Margin = TimeSpan.FromSeconds(15);

    /// <summary>
    /// How long requests and messages under way may go on when the host stops.
    /// </summary>
    public TimeSpan GracePeriod { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// What was cut off at the end of the grace period gets this long to clean up.
    /// </summary>
    public static TimeSpan Unwinding { get; } = TimeSpan.FromSeconds(5);

    // For what stops after the work: Chrome, the last webhooks, the logs
    private static readonly TimeSpan Rest = TimeSpan.FromSeconds(7);

    /// <summary>
    /// The longest a stop may take, which the container's <c>stop_grace_period</c> has to exceed.
    /// </summary>
    public TimeSpan Limit => GracePeriod + Unwinding + Rest;

    /// <summary>
    /// Reads the settings.
    /// </summary>
    /// <param name="configuration">The configuration to read.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="InvalidOperationException">
    /// A setting is wrong; the message says what to write.
    /// </exception>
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
        // Read by hand, since the binder would take 30 for 30 days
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
