using System.Security.Claims;
using Crawlstone.Engine.Features.Jobs.Views;
using Crawlstone.Jobs.Formats;
using Crawlstone.Security.SignIn;
using Microsoft.AspNetCore.Authorization;

namespace Crawlstone.Components.Jobs;

public partial class JobDetailPage
{
    // Grows with each read, so a slow one never replaces a newer one
    private int _reads;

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

    // None for somebody who may not see jobs
    private async Task<ClaimsPrincipal?> FindAllowedUserAsync()
    {
        if (Authentication is null) return null;

        var state = await Authentication;
        var decision = await Authorization.AuthorizeAsync(state.User, SignInPolicies.Dashboard);

        return decision.Succeeded
            ? state.User
            : null;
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
}

// Whether the job page still loads, shows its job, or why it shows none
internal enum LoadState
{
    Loading,
    Forbidden,
    Missing,
    Failed,
    Ready
}
