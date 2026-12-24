using System.Globalization;
using Crawlstone.Engine.Features;
using Crawlstone.Features.Playground.Runs;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Features.Playground.Pages;

/// <summary>What became of a tab's last run.</summary>
public sealed partial class RunOutcome<TResult>
{
    [Parameter, EditorRequired]
    public PlaygroundRun<TResult> Run { get; set; } = null!;

    /// <summary>What is being done right now, as a few words without a full stop.</summary>
    [Parameter, EditorRequired]
    public string Doing { get; set; } = "";

    /// <summary>What a cancelled run leaves behind, if anything.</summary>
    [Parameter]
    public string? AfterCancel { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnRetry { get; set; }

    [Parameter]
    public string? RetryNote { get; set; }

    [Parameter, EditorRequired]
    public RenderFragment<TResult> ChildContent { get; set; } = null!;

    /// <summary>What stands here before the first run.</summary>
    [Parameter, EditorRequired]
    public RenderFragment Empty { get; set; } = null!;

    // A failure is an alert of its own
    private string Announcement =>
        Run switch
        {
            { IsRunning: true } => Doing,
            { IsCancelled: true } => "Cancelled",
            { Result: not null } => "The result is here",
            _ => ""
        };

    private string Seconds => string.Create(CultureInfo.CurrentCulture, $"{Run.Elapsed.TotalSeconds:0} s");
}
