using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Features.Jobs.Views;
using Crawlstone.Engine.Infrastructure.Callers;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Features.Jobs.Pages;

/// <summary>Says what running a job again does, and starts it once.</summary>
public sealed partial class RunAgainDialog : IDisposable
{
    private readonly CancellationTokenSource _left = new();

    private RunAgainPlan? _plan;

    private string? _problem;

    private bool _pending;

    private bool _wasOpen;

    [Inject]
    private IJobDetail Detail { get; set; } = null!;

    [Parameter, EditorRequired]
    public Guid JobId { get; set; }

    [Parameter, EditorRequired]
    public Caller Caller { get; set; } = null!;

    [Parameter]
    public bool Open { get; set; }

    [Parameter]
    public EventCallback<bool> OpenChanged { get; set; }

    [Parameter]
    public EventCallback<Guid> Started { get; set; }

    private string? Description
    {
        get
        {
            if (_plan is not { Problem: null } plan) return null;

            var what = plan.Kind is JobKind.Crawl
                ? $"Starts a new crawl at {plan.Url} with the same settings."
                : plan.Addresses == 1
                    ? "Scrapes the same address again, as a new job."
                    : $"Scrapes the same {plan.Addresses:N0} addresses again, as a new job.";
            var reused = (plan.SendsHeaders, plan.RunsActions) switch
            {
                (true, true) => " Its stored headers are sent and its actions run again.",
                (true, false) => " Its stored headers are sent again.",
                (false, true) => " Its actions run again.",
                _ => ""
            };
            var webhook = plan.HasWebhook ? " Its webhook gets the events again." : "";

            return what + reused + webhook;
        }
    }

    protected override async Task OnParametersSetAsync()
    {
        if (Open == _wasOpen) return;

        _wasOpen = Open;
        if (!Open) return;

        _plan = null;
        _problem = null;
        try
        {
            _plan = await Detail.PlanRunAgainAsync(JobId, _left.Token);
            _problem = _plan.Problem;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _problem = "This couldn't be checked. Close and try again.";
        }
    }

    private async Task StartAsync()
    {
        // "Not now" was pressed before, and this before the browser heard of it
        if (!Open) return;

        _pending = true;
        _problem = null;
        try
        {
            var result = await Detail.RunAgainAsync(JobId, Caller, _left.Token);
            _problem = result.Problem;
            if (result.JobId is { } id) await Started.InvokeAsync(id);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _problem = "The job couldn't be started. Look in the jobs list before you try again.";
        }
        finally
        {
            _pending = false;
        }
    }

    private Task ChangeAsync(bool open) => _pending ? Task.CompletedTask : OpenChanged.InvokeAsync(open);

    public void Dispose()
    {
        _left.Cancel();
        _left.Dispose();
    }
}
