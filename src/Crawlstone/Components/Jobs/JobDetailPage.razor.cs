using Crawlstone.Common.Formats;
using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Features.Jobs.Views;
using Crawlstone.Engine.Infrastructure.Authentication;
using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Infrastructure.Live;
using Crawlstone.Jobs.Formats;
using Crawlstone.Security.SignIn;
using Crawlstone.Ui.DataDisplay.Code;
using Crawlstone.Ui.Forms.Filters;
using Crawlstone.Ui.Foundations.Icons;
using Crawlstone.Ui.Overlays.Menus;
using Crawlstone.Ui.Overlays.Toasts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;

namespace Crawlstone.Components.Jobs;

/// <summary>One job: what was asked, how far it is, its pages and webhook, and cancel or run again.</summary>
public sealed partial class JobDetailPage : IAsyncDisposable
{
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(500);

    private CancellationTokenSource _shown = new();

    private LiveRefresh? _live;

    private ITimer? _expiry;

    private FilterAddress _address = null!;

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

    protected override void OnInitialized() => _address = new FilterAddress(Navigation, JS, Time);

    protected override async Task OnParametersSetAsync()
    {
        if (Id == _shownId) return;

        Reset();
        _shownId = Id;
        var shown = _shown;

        var user = Authentication is null ? null : (await Authentication).User;
        var allowed = user is not null
            && (await Authorization.AuthorizeAsync(user, SignInPolicies.Dashboard)).Succeeded;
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
            if (!IsNewest(shown, read)) return;

            // The job alone is shown already when its deliveries failed
            if (_state is LoadState.Ready) _live?.Request();
            else _state = LoadState.Failed;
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

    // What fails is logged and asked again by `LiveRefresh`, what is shown stays meanwhile
    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        var shown = _shown;
        var read = ++_reads;
        try
        {
            await ReadAsync(shown, read, cancellationToken);
        }
        catch (Exception) when (!IsNewest(shown, read))
        {
            // A newer read shows what this one didn't
        }
        catch (Exception) when (_state is LoadState.Loading)
        {
            _state = LoadState.Failed;
            throw;
        }
        finally
        {
            if (shown == _shown) StateHasChanged();
        }
    }

    private bool IsNewest(CancellationTokenSource shown, int read) => shown == _shown && read == _reads;

    private async Task ReadAsync(CancellationTokenSource shown, int read, CancellationToken cancellationToken)
    {
        var job = await Detail.ReadAsync(_jobId, cancellationToken);
        if (!IsNewest(shown, read)) return;

        if (job is null)
        {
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
        if (!job.HasWebhook || job.IsExpired) return;

        try
        {
            var deliveries = await Detail.ListDeliveriesAsync(_jobId, cancellationToken);
            if (!IsNewest(shown, read)) return;

            _deliveries = deliveries;
            _deliveriesFailed = false;
        }
        catch (Exception) when (!shown.IsCancellationRequested)
        {
            if (!IsNewest(shown, read)) return;

            _deliveriesFailed = true;
            throw;
        }
    }

    // Said when the job ends, passes a quarter or gets its first warning, not for each page
    private void Announce(JobDetails? before, JobDetails now)
    {
        if (before is null) return;

        if (before.Status != now.Status) _announcement = ProgressWords.Of(now);
        else if (before.Warnings.Count == 0 && now.Warnings.Count > 0) _announcement = $"Warning: {now.Warnings[0]}";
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
        var seconds = Math.Clamp(wait.TotalSeconds, 1, TimeSpan.FromDays(1).TotalSeconds);
        _expiry = Time.CreateTimer(
            _ => _live?.Request(), null, TimeSpan.FromSeconds(seconds), Timeout.InfiniteTimeSpan);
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
        await LoadAsync();
    }

    private void Act(JobDetails job)
    {
        if (job.IsRunning) _cancelling = true;
        else _running = true;
    }

    // Not for somebody who has left meanwhile
    private async Task ShowStartedAsync(Guid id)
    {
        _running = false;
        Toasts.Show("Job started");
        await _address.GoToAsync($"/jobs/{id}");
    }

    private void Open(JobPageRow row) => _opened = row;

    private Task ChooseStateAsync(JobPageState? state) =>
        _address.SetAsync("state", state?.ToString().ToLowerInvariant());

    private async Task CopyIdAsync()
    {
        await using var clipboard = new ClipboardModule(JS);
        var copied = await clipboard.WriteTextAsync(_jobId.ToString());
        Toasts.Show(copied ? "Job ID copied" : "The job ID couldn't be copied");
    }

    private static string TitleOf(JobDetails job) =>
        $"{job.Kind.Label} of {JobWords.NameOf(job.Kind, job.Url, job.Host)}";

    private static string StartedBy(JobDetails job) =>
        job.StartedBy is { } by
            ? $"Started {(job.StartedWithKey ? "with the API key" : "by")} {by}"
            : "Started";

    public async ValueTask DisposeAsync()
    {
        _live?.Dispose();
        _expiry?.Dispose();
        await _shown.CancelAsync();
        _shown.Dispose();
        if (_address is not null) await _address.DisposeAsync();
    }
}
