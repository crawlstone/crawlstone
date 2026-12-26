using Crawlstone.Engine.Settings;
using Crawlstone.Engine.Settings.Results;

namespace Crawlstone.Tests.Components.Settings.Support;

// Ends when its test says so
public sealed class StubSettingsTest(string section) : ISettingsTest
{
    private readonly TaskCompletionSource<SettingsTestResult> _found = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private int _runs;

    public string Section => section;

    public string Name => "model";

    public bool IsReady { get; set; } = true;

    public bool IgnoresItsToken { get; set; }

    // The first run, which begins off the page's thread and renders nothing
    public Task Started => _started.Task;

    public int Runs => Volatile.Read(ref _runs);

    public void Finds(bool works, string message) => _found.TrySetResult(new SettingsTestResult(works, message));

    public Task<SettingsTestResult> RunAsync(CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _runs);
        _started.TrySetResult();

        return IgnoresItsToken
            ? _found.Task
            : _found.Task.WaitAsync(cancellationToken);
    }
}
