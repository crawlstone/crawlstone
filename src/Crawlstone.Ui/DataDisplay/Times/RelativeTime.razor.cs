using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.DataDisplay.Times;

/// <summary>
/// A moment as people say it ("2 h ago"), with the exact local time on hover.
/// It rereads the clock every minute, so the wording stays true while it shows.
/// </summary>
public partial class RelativeTime : IDisposable
{
    // The HTML datetime attribute takes at most three fractional digits, so the round-trip format would be invalid
    private const string MachineFormat = "yyyy-MM-dd'T'HH:mm:ss'Z'";

    // From a month away, a count of days says less than the date
    private static readonly TimeSpan DateThreshold = TimeSpan.FromDays(30);

    private static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(1);

    private ITimer? _refresh;

    [Inject]
    private TimeProvider Time { get; set; } = null!;

    // The browser's zone, which the shell cascades; without it, the server's
    [CascadingParameter]
    private TimeZoneInfo? Zone { get; set; }

    /// <summary>
    /// The moment, in the past or the future.
    /// </summary>
    [Parameter, EditorRequired]
    public DateTimeOffset At { get; set; }

    private string MachineTime => At.UtcDateTime.ToString(MachineFormat, CultureInfo.InvariantCulture);

    private string AbsoluteTime => Local("d MMM yyyy, HH:mm");

    private string Text
    {
        get
        {
            var elapsed = Time.GetUtcNow() - At;
            var distance = elapsed.Duration();

            if (distance >= DateThreshold) return Local("d MMM yyyy");
            if (distance < TimeSpan.FromMinutes(1)) return "just now";

            var (count, ago, ahead) = Unit(distance);
            var phrase = elapsed > TimeSpan.Zero
                ? ago
                : ahead;

            return string.Format(CultureInfo.CurrentCulture, phrase, count);
        }
    }

    protected override void OnInitialized() =>
        _refresh = Time.CreateTimer(Refresh, state: null, RefreshInterval, RefreshInterval);

    // The nearest whole unit and its phrases: 2 h 59 min ahead is "in 3 h", 90 minutes ago "2 h ago"
    private static (int Count, string Ago, string Ahead) Unit(TimeSpan distance)
    {
        var minutes = Nearest(distance.TotalMinutes);
        if (minutes < 60) return (minutes, "{0} min ago", "in {0} min");

        var hours = Nearest(distance.TotalHours);
        if (hours < 24) return (hours, "{0} h ago", "in {0} h");

        return (Nearest(distance.TotalDays), "{0} d ago", "in {0} d");
    }

    // Half a unit counts as the next one, as people round "an hour and a half" up
    private static int Nearest(double count) => (int)Math.Round(count, MidpointRounding.AwayFromZero);

    private string Local(string format)
    {
        var local = TimeZoneInfo.ConvertTime(At, Zone ?? Time.LocalTimeZone);
        return local.ToString(format, CultureInfo.CurrentCulture);
    }

    // A timer callback returns nothing, so the render it starts runs on without it
    private void Refresh(object? state) => _ = InvokeAsync(StateHasChanged);

    public void Dispose() => _refresh?.Dispose();
}
