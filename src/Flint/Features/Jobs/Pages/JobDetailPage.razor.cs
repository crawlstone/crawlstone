using System.Text.Encodings.Web;
using System.Text.Json;
using Flint.Components.Ui.Foundations;
using Flint.Components.Ui.Overlays;
using Flint.Components.Words;
using Flint.Infrastructure.Authentication;
using Flint.Infrastructure.Authorization;
using Flint.Infrastructure.Callers;
using Flint.Infrastructure.Live;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;

namespace Flint.Features.Jobs.Pages;

/// <summary>One job: what was asked, how far it is, its pages and webhook, and cancel or run again.</summary>
public sealed partial class JobDetailPage : IDisposable
{
    // How often a failed read is tried again before the page waits for the next update
    private const int Retries = 20;

    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(500);

    private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(30);

    private static readonly JsonSerializerOptions Indented =
        new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private CancellationTokenSource _shown = new();

    private LiveRefresh? _live;

    private ITimer? _expiry;

    private ITimer? _retry;

    private int _failures;

    // Grows with each read, so a slow one never replaces a newer one
    private int _reads;

    private string? _shownId;

    private Guid _jobId;

    private Caller? _caller;

    private LoadState _state = LoadState.Loading;

    private JobDetails? _job;

    private DeliveryList? _deliveries;

    private bool _deliveriesFailed;

    private bool _hadJob;

    private JobPageRow? _opened;

    private bool _cancelling;

    private bool _running;

    private int _revision;

    private string _announcement = "";

    private enum LoadState
    {
        Loading,
        Forbidden,
        Missing,
        Failed,
        Ready
    }

    [Inject]
    private IJobDetail Detail { get; set; } = null!;

    [Inject]
    private ILiveFeed Feed { get; set; } = null!;

    [Inject]
    private TimeProvider Time { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Inject]
    private IAuthorizationService Authorization { get; set; } = null!;

    [Inject]
    private ToastService Toasts { get; set; } = null!;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [CascadingParameter]
    private Task<AuthenticationState>? Authentication { get; set; }

    [Parameter]
    public string? Id { get; set; }

    [SupplyParameterFromQuery(Name = "state")]
    private string? State { get; set; }

    private JobPageState? ChosenState =>
        Enum.TryParse<JobPageState>(State, ignoreCase: true, out var state) && Enum.IsDefined(state)
            ? state
            : null;

    private IReadOnlyList<DropdownMenuEntry> Overflow =>
    [
        new DropdownMenuItem("Copy job ID", IconName.Copy, OnSelect: EventCallback.Factory.Create(this, CopyIdAsync))
    ];

    protected override async Task OnParametersSetAsync()
    {
        if (Id == _shownId) return;

        Reset();
        _shownId = Id;
        var shown = _shown;

        var user = Authentication is null ? null : (await Authentication).User;
        var allowed = user is not null
            && (await Authorization.AuthorizeAsync(user, Policies.Dashboard)).Succeeded;
        if (shown != _shown) return;

        if (!allowed)
        {
            _state = LoadState.Forbidden;
            return;
        }

        _caller = user!.Caller;
        if (!Guid.TryParse(Id, out _jobId))
        {
            _state = LoadState.Missing;
            return;
        }

        var topic = LiveTopics.Job(_jobId);
        _live = new LiveRefresh(Feed, Time, Interval, ct => InvokeAsync(() => RefreshAsync(ct)), topic);
        await LoadAsync();
    }

    // Everything of the job shown before goes, its subscription first
    private void Reset()
    {
        _live?.Dispose();
        _live = null;
        _expiry?.Dispose();
        _expiry = null;
        ForgetFailures();
        _shown.Cancel();
        _shown.Dispose();
        _shown = new CancellationTokenSource();
        _state = LoadState.Loading;
        _job = null;
        _deliveries = null;
        _deliveriesFailed = false;
        _hadJob = false;
        _opened = null;
        _cancelling = false;
        _running = false;
        _announcement = "";
    }

    private async Task LoadAsync()
    {
        var shown = _shown;
        var read = ++_reads;
        try
        {
            await ReadAsync(shown, read, shown.Token);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            if (IsNewest(shown, read)) _state = LoadState.Failed;
        }
        catch (OperationCanceledException) when (shown.IsCancellationRequested)
        {
            // Another job is shown now
        }
    }

    private async Task RetryAsync()
    {
        _state = LoadState.Loading;
        await LoadAsync();
    }

    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        var shown = _shown;
        var read = ++_reads;
        try
        {
            await ReadAsync(shown, read, cancellationToken);
        }
        // One that ran out of time too: after the last update of a job nothing else would ask
        catch (Exception) when (!shown.IsCancellationRequested)
        {
            // What is shown stays
            if (IsNewest(shown, read)) AskAgain();
        }

        if (shown == _shown) StateHasChanged();
    }

    private bool IsNewest(CancellationTokenSource shown, int read) => shown == _shown && read == _reads;

    private async Task ReadAsync(CancellationTokenSource shown, int read, CancellationToken cancellationToken)
    {
        var job = await Detail.ReadAsync(_jobId, cancellationToken);
        if (!IsNewest(shown, read)) return;

        if (job is null)
        {
            ForgetFailures();
            _job = null;
            _state = LoadState.Missing;
            return;
        }

        Announce(_job, job);
        _job = job;
        _hadJob = true;
        _state = LoadState.Ready;
        _revision++;
        WatchExpiry(job);
        if (job.IsExpired) _deliveries = null;
        if (!job.HasWebhook || job.IsExpired)
        {
            ForgetFailures();
            return;
        }

        try
        {
            var deliveries = await Detail.ListDeliveriesAsync(_jobId, cancellationToken);
            if (!IsNewest(shown, read)) return;

            _deliveries = deliveries;
            _deliveriesFailed = false;
            ForgetFailures();
        }
        catch (Exception) when (!shown.IsCancellationRequested)
        {
            if (!IsNewest(shown, read)) return;

            _deliveriesFailed = true;
            AskAgain();
        }
    }

    // Each wait twice as long as the one before, up to the longest
    private void AskAgain()
    {
        _retry?.Dispose();
        _retry = null;
        if (_failures == Retries)
        {
            if (_state is LoadState.Loading) _state = LoadState.Failed;
            return;
        }

        var wait = TimeSpan.FromSeconds(Math.Min(Math.Pow(2, _failures), LongestWait.TotalSeconds));
        _failures++;
        _retry = Time.CreateTimer(_ => _live?.Request(), null, wait, Timeout.InfiniteTimeSpan);
    }

    private void ForgetFailures()
    {
        _retry?.Dispose();
        _retry = null;
        _failures = 0;
    }

    // Said when the job ends or passes a quarter, not for each page
    private void Announce(JobDetails? before, JobDetails now)
    {
        if (before is null) return;

        if (before.Status != now.Status) _announcement = ProgressWords.Of(now);
        else if (now.IsRunning && QuarterOf(now) > QuarterOf(before)) _announcement = ProgressWords.Of(now);
    }

    private static int QuarterOf(JobDetails job) =>
        job.Total == 0 ? 0 : (job.Completed + job.Failed) * 4 / job.Total;

    // The sweep tells nothing when it deletes, so the page looks when the time has come
    private void WatchExpiry(JobDetails job)
    {
        _expiry?.Dispose();
        _expiry = null;
        if (job.IsExpired || job.ExpiresAt is not { } expires) return;

        var wait = expires - Time.GetUtcNow();
        if (wait <= TimeSpan.Zero) return;

        var longest = TimeSpan.FromDays(1);
        _expiry = Time.CreateTimer(
            _ => _live?.Request(), null, wait < longest ? wait : longest, Timeout.InfiniteTimeSpan);
    }

    private async Task CancelAsync()
    {
        var shown = _shown;
        var status = await Detail.CancelAsync(_jobId, _caller!, shown.Token);
        if (shown != _shown) return;

        _cancelling = false;
        Toasts.Show(status switch
        {
            JobStatus.Cancelled => "Job cancelled",
            null => "The job no longer exists",
            _ => "The job had already ended"
        });
        // The cancel is through: the dialog closes now, and a read that fails is none of its business
        StateHasChanged();
        await RefreshAsync(shown.Token);
    }

    private void ShowStarted(Guid id)
    {
        _running = false;
        Toasts.Show("Job started");
        Navigation.NavigateTo($"/jobs/{id}");
    }

    private void Open(JobPageRow row) => _opened = row;

    private void ChooseState(JobPageState? state) =>
        Navigation.NavigateTo(
            Navigation.GetUriWithQueryParameter("state", state?.ToString().ToLowerInvariant()), replace: true);

    private async Task CopyIdAsync()
    {
        await using var clipboard = new Components.Ui.DataDisplay.ClipboardModule(JS);
        var copied = await clipboard.WriteTextAsync(_jobId.ToString());
        Toasts.Show(copied ? "Job ID copied" : "The job ID couldn't be copied");
    }

    private static string TitleOf(JobDetails job) =>
        $"{job.Kind.Label} of {JobWords.NameOf(job.Kind, job.Url, job.Host)}";

    private static string StartedBy(JobDetails job) =>
        job.StartedBy is { } by
            ? $"Started {(job.StartedWithKey ? "with the API key" : "by")} {by}"
            : "Started";

    private static string Pretty(JsonElement request) => JsonSerializer.Serialize(request, Indented);

    public void Dispose()
    {
        _live?.Dispose();
        _expiry?.Dispose();
        _retry?.Dispose();
        _shown.Cancel();
        _shown.Dispose();
    }
}
