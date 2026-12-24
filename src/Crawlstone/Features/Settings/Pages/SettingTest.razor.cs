using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Settings;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Features.Settings.Pages;

/// <summary>The button of a test and what it found, until a setting changes.</summary>
public sealed partial class SettingTest : IDisposable
{
    private CancellationTokenSource _left = new();

    private SettingsTestResult? _result;

    private bool _running;

    private int _shownRevision;

    [Parameter, EditorRequired]
    public ISettingsTest Test { get; set; } = null!;

    /// <summary>Changes with every setting the test may use: a result holds for those it was found with.</summary>
    [Parameter, EditorRequired]
    public int Revision { get; set; }

    /// <summary>While something typed in the section is not saved, since only saved settings are tried.</summary>
    [Parameter]
    public bool HasUnsaved { get; set; }

    protected override void OnInitialized() => _shownRevision = Revision;

    protected override void OnParametersSet()
    {
        if (Revision == _shownRevision) return;

        _shownRevision = Revision;
        GiveUp();
        _left = new CancellationTokenSource();
        _result = null;
        _running = false;
    }

    private async Task RunAsync()
    {
        if (_running) return;

        var left = _left.Token;
        _running = true;
        _result = null;

        try
        {
            // Off the circuit, which goes on answering while a service takes its time
            var work = Task.Run(() => Test.RunAsync(left), left);
            Observe(work);

            // Given up at once, also by a test that doesn't: the button starts no other one before this ends
            var result = await work.WaitAsync(left);
            if (left.IsCancellationRequested) return;

            _result = result;
            _running = false;
        }
        catch (OperationCanceledException) when (left.IsCancellationRequested)
        {
            // The page is gone, or another test took this one's place
        }
    }

    // Nobody awaits the failure of a test that was given up
    private static void Observe(Task work) =>
        work.ContinueWith(
            failed => failed.Exception,
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);

    private void GiveUp()
    {
        _left.Cancel();
        _left.Dispose();
    }

    public void Dispose() => GiveUp();
}
