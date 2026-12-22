using System.Globalization;
using Flint.Infrastructure.Live;
using Microsoft.AspNetCore.Components;

namespace Flint.Features.Activity.Pages;

/// <summary>Whether Flint is healthy and what it does: the last 24 hours, running jobs, failures, outages.</summary>
public sealed partial class ActivityPage : IDisposable
{
    // As long as the summary is cached
    private static readonly TimeSpan SummaryInterval = TimeSpan.FromSeconds(15);

    private static readonly TimeSpan JobsInterval = TimeSpan.FromMilliseconds(500);

    private readonly CancellationTokenSource _left = new();

    private readonly List<LiveRefresh> _live = [];

    private ActivitySummary? _summary;

    private IReadOnlyList<RunningJob> _jobs = [];

    private IReadOnlyList<ActivityNotice> _notices = [];

    private bool _failed;

    [Inject]
    private IActivityReader Reader { get; set; } = null!;

    [Inject]
    private ILiveFeed Feed { get; set; } = null!;

    [Inject]
    private TimeProvider Time { get; set; } = null!;

    private string Sentence
    {
        get
        {
            var total = _summary!.Total;
            var share = 100.0 * _summary.Failed / total;
            var requests = total == 1 ? "1 request" : $"{total.ToString("N0", CultureInfo.CurrentCulture)} requests";
            var failed = share is > 0 and < 1
                ? "under 1 % failed"
                : $"{share.ToString("0", CultureInfo.CurrentCulture)} % failed";
            var median = _summary.Median is { } time ? $", median {RequestWords.DurationOf(time)}" : "";

            return $"{requests} in the last 24 hours, {failed}{median}.";
        }
    }

    protected override async Task OnInitializedAsync()
    {
        _live.Add(new LiveRefresh(
            Feed, Time, SummaryInterval, () => InvokeAsync(LoadAndRenderAsync), LiveTopics.Requests));
        _live.Add(new LiveRefresh(
            Feed, Time, JobsInterval, () => InvokeAsync(LoadAndRenderAsync), LiveTopics.Jobs));

        await LoadAsync();
    }

    private async Task LoadAndRenderAsync()
    {
        await LoadAsync();
        StateHasChanged();
    }

    private async Task LoadAsync()
    {
        try
        {
            var summary = await Reader.GetSummaryAsync(_left.Token);
            _jobs = await Reader.ListRunningJobsAsync(_left.Token);
            _notices = await Reader.ListNoticesAsync(_left.Token);
            _summary = summary;
            _failed = false;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // What is on screen stays; only a page without anything says it failed
            _failed = _summary is null;
        }
    }

    private static string ProgressOf(RunningJob job) =>
        $"{job.Done.ToString("N0", CultureInfo.CurrentCulture)} of "
        + $"{job.Total.ToString("N0", CultureInfo.CurrentCulture)} pages";

    private static string TimesOf(int count) =>
        count == 1
            ? "Once"
            : $"{count.ToString("N0", CultureInfo.CurrentCulture)} times";

    private static string LinkOf(FailureGroup group)
    {
        var link = "/request-log?range=24h&outcome=failed";
        if (group.ErrorCode is { } code) link += $"&error={Uri.EscapeDataString(code)}";
        link += group.Host is { } host
            ? $"&host={Uri.EscapeDataString(host)}"
            : "&nohost=true";

        return link;
    }

    public void Dispose()
    {
        _live.ForEach(refresh => refresh.Dispose());
        _left.Cancel();
        _left.Dispose();
    }
}
