using Microsoft.Playwright;

namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>
/// Tells whether a page's scripts are at work, which the network doesn't show: they compute, or the machine is slow.
/// </summary>
internal sealed class PageWork(ICDPSession session)
{
    // What animates or ticks takes less of the time
    private const double ShareOfWork = 0.3;

    private (double Time, double Worked)? _mark;

    private bool _isEnabled;

    /// <summary>Whether the page worked for much of the time since it was asked last.</summary>
    public async Task<bool> ReadAsync()
    {
        var before = _mark;
        _mark = await MeasureAsync();
        if (before is not { } start || _mark is not { } end) return false;

        // Another page counts from the beginning again
        return end.Time > start.Time && end.Worked - start.Worked > (end.Time - start.Time) * ShareOfWork;
    }

    private async Task<(double Time, double Worked)?> MeasureAsync()
    {
        try
        {
            if (!_isEnabled) await session.SendAsync("Performance.enable");
            _isEnabled = true;

            var answer = await session.SendAsync("Performance.getMetrics");
            var metrics = answer!.Value
                .GetProperty("metrics")
                .EnumerateArray()
                .ToDictionary(metric => metric.GetProperty("name").GetString()!,
                    metric => metric.GetProperty("value").GetDouble());

            return (metrics["Timestamp"], metrics["TaskDuration"]);
        }
        catch (PlaywrightException)
        {
            // A page that leaves can't be measured, and what reads the next one fails by itself
            return null;
        }
    }
}
