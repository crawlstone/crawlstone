using Flint.Features.Settings;

namespace Flint.Tests.Features.Settings.Support;

// Ends when its test says so
public sealed class StubSettingsTest(string settingPath) : ISettingsTest
{
    private readonly TaskCompletionSource<SettingsTestResult> _found = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private int _runs;

    public string SettingPath => settingPath;

    public string Name => "Brave";

    public bool IsReady { get; set; } = true;

    public bool IgnoresItsToken { get; set; }

    public int Runs => Volatile.Read(ref _runs);


    public void Finds(bool works, string message) => _found.TrySetResult(new SettingsTestResult(works, message));

    public Task<SettingsTestResult> RunAsync(CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _runs);

        return IgnoresItsToken
            ? _found.Task
            : _found.Task.WaitAsync(cancellationToken);
    }
}
