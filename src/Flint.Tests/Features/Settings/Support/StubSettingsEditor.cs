using Flint.Features.Settings;
using Flint.Features.Settings.Pages;
using Flint.Infrastructure.Callers;
using Flint.Infrastructure.Settings;

namespace Flint.Tests.Features.Settings.Support;

// Only what the pages' tests read: a failure or an answer still on its way, and what was asked
public sealed class StubSettingsEditor : ISettingsEditor
{
    public Exception? Failure { get; set; }

    public bool Holds { get; set; }

    public bool Rotates { get; set; }

    // Each rotation waits here until the test answers it
    public List<TaskCompletionSource<string?>> Rotations { get; } = [];

    // What changes and resets answer, in the order asked
    public Queue<SettingResult> Results { get; } = [];

    public int Changes { get; private set; }

    public int Resets { get; private set; }

    public IReadOnlyList<SettingsSection> Sections { get; } = [];

    public Task<IReadOnlyList<SettingState>> ListAsync(CancellationToken cancellationToken)
    {
        if (Holds) return new TaskCompletionSource<IReadOnlyList<SettingState>>().Task;

        return Failure is null
            ? Task.FromResult<IReadOnlyList<SettingState>>([])
            : Task.FromException<IReadOnlyList<SettingState>>(Failure);
    }

    public Task<SettingResult> ChangeAsync(
        string path, string value, int expectedVersion, Caller by, CancellationToken cancellationToken)
    {
        Changes++;

        return Task.FromResult(Results.Dequeue());
    }

    public Task<SettingResult> ResetAsync(
        string path, int expectedVersion, Caller by, CancellationToken cancellationToken)
    {
        Resets++;

        return Task.FromResult(Results.Dequeue());
    }

    public bool CanRotate(string path) => Rotates;

    public Task<string?> RotateAsync(
        string path, int expectedVersion, Caller by, CancellationToken cancellationToken)
    {
        var rotation = new TaskCompletionSource<string?>();
        Rotations.Add(rotation);

        return rotation.Task;
    }
}
