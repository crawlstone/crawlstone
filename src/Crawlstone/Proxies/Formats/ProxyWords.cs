using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Proxies;
using Crawlstone.Engine.Features.Proxies.Health;
using Crawlstone.Proxies.ValueObjects;
using Crawlstone.Ui.Primitives;

namespace Crawlstone.Proxies.Formats;

// The words and figures the page shows for a proxy
internal static class ProxyWords
{
    private const int LongestChange = 100;

    private static readonly TimeSpan Day = TimeSpan.FromHours(24);

    public static ProxyStatus StatusOf(ProxyState state)
    {
        if (!state.Proxy.Enabled) return ProxyStatus.Disabled;
        if (state.Health is not { } health) return ProxyStatus.NotTested;
        if (health.IsResting) return ProxyStatus.Resting;
        if (health.FailuresInARow > 0) return ProxyStatus.Failing;

        // A test that could not tell is none
        return health.Successes == 0 && health.LastCheck?.Passed is not true
            ? ProxyStatus.NotTested
            : ProxyStatus.Available;
    }

    public static string LabelOf(ProxyStatus status) =>
        status switch
        {
            ProxyStatus.Available => "Available",
            ProxyStatus.NotTested => "Not tested yet",
            ProxyStatus.Failing => "Failing",
            ProxyStatus.Resting => "Resting",
            _ => "Disabled"
        };

    public static Tone ToneOf(ProxyStatus status) =>
        status switch
        {
            ProxyStatus.Available => Tone.Success,
            ProxyStatus.NotTested => Tone.Info,
            ProxyStatus.Failing or ProxyStatus.Resting => Tone.Warning,
            _ => Tone.Neutral
        };

    public static string SchemeOf(ProxyScheme scheme) =>
        scheme switch
        {
            ProxyScheme.Http => "HTTP",
            ProxyScheme.Https => "HTTPS",
            _ => "SOCKS5"
        };

    /// <summary>The fields somebody else changed, as they are now; of a password only that it is another one.</summary>
    public static IReadOnlyList<string> ChangesOf(ProxyEndpoint seen, ProxyEndpoint now)
    {
        var fields = new (string Label, string? Old, string? New)[]
        {
            ("Type", SchemeOf(seen.Scheme), SchemeOf(now.Scheme)),
            ("Host", seen.Host, now.Host),
            ("Port", $"{seen.Port}", $"{now.Port}"),
            ("User", seen.User, now.User),
            ("Country", seen.Country, now.Country),
            ("Name", seen.Label, now.Label),
            ("Note", seen.Note, now.Note)
        };

        var changes = fields
            .Where(field => field.Old != field.New)
            .Select(field => $"{field.Label}: {Shortened(field.New) ?? "empty"}")
            .ToList();

        if (seen.PasswordProtected != now.PasswordProtected) changes.Add(PasswordOf(now));

        return changes;
    }

    // A long note would push the form off the screen
    private static string? Shortened(string? text) =>
        text?.Length > LongestChange
            ? $"{text[..LongestChange]}…"
            : text;

    private static string PasswordOf(ProxyEndpoint now) =>
        now.PasswordProtected is null
            ? "The password was removed."
            : "The password was changed.";

    public static string LastDayOf(ProxyHealth? health, DateTimeOffset now)
    {
        var hours = health?.Hours.Where(hour => hour.Start > now - Day).ToList() ?? [];
        var worked = hours.Sum(hour => hour.Successes);
        var total = worked + hours.Sum(hour => hour.Failures);

        return total == 0
            ? "Not used"
            : $"{worked:N0} of {total:N0} worked";
    }
}
