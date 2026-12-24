using Crawlstone.Components.Words;
using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Features.Jobs.Views;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Features.Jobs.Pages;

/// <summary>What one page of a job brought, beside the table.</summary>
public sealed partial class JobPageSheet : IDisposable
{
    private readonly CancellationTokenSource _left = new();

    private JobPageRow? _row;

    private JobPageContent? _content;

    private bool _failed;

    private bool _gone;

    private int _revision;

    private bool _expired;

    // Grows with each load, so a slow one never replaces a newer one
    private int _load;

    [Inject]
    private IJobDetail Detail { get; set; } = null!;

    [Parameter, EditorRequired]
    public Guid JobId { get; set; }

    /// <summary>The row opened, null while the sheet is closed.</summary>
    [Parameter]
    public JobPageRow? Row { get; set; }

    /// <summary>Grows whenever the job changed.</summary>
    [Parameter]
    public int Revision { get; set; }

    [Parameter]
    public bool IsExpired { get; set; }

    [Parameter]
    public EventCallback Closed { get; set; }

    private string GoneText =>
        IsExpired
            ? "The pages of this job were deleted."
            : "This page no longer exists.";

    // Only a page that may still change is read again
    private bool IsUnfinished => _content?.Page.State is JobPageState.Pending or JobPageState.Dispatched;

    protected override async Task OnParametersSetAsync()
    {
        if (Row is null)
        {
            // What is shown stays while the sheet closes
            _load++;
            return;
        }

        var isOther = Row.Id != _row?.Id;
        var hasChanged = Revision != _revision || IsExpired != _expired;
        _revision = Revision;
        _expired = IsExpired;
        if (isOther)
        {
            _row = Row;
            _content = null;
            _gone = false;
            _failed = false;
            await LoadAsync();
        }
        else if (hasChanged && (IsUnfinished || IsExpired))
        {
            await LoadAsync();
        }
    }

    private async Task LoadAsync()
    {
        if (_row is not { } row) return;

        var load = ++_load;
        _failed = false;
        if (IsExpired)
        {
            _content = null;
            _gone = true;
            return;
        }

        try
        {
            var content = await Detail.ReadPageAsync(JobId, row.Id, _left.Token);
            if (load != _load) return;

            _content = content;
            _gone = content is null;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            if (load == _load) _failed = true;
        }
    }

    private Task ChangeAsync(bool open)
    {
        if (open) return Task.CompletedTask;

        _row = null;
        return Closed.InvokeAsync();
    }

    private RenderFragment Facts(JobPageContent content) => builder =>
    {
        builder.OpenComponent<JobPageFacts>(0);
        builder.AddAttribute(1, nameof(JobPageFacts.Content), content);
        builder.CloseComponent();
    };

    public void Dispose()
    {
        _left.Cancel();
        _left.Dispose();
    }
}
