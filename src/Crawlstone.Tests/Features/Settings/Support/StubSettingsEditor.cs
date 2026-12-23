using Crawlstone.Features.Settings;
using Crawlstone.Features.Settings.Pages;
using Crawlstone.Infrastructure.Callers;
using Crawlstone.Infrastructure.Settings;

namespace Crawlstone.Tests.Features.Settings.Support;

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

    // The version each change, reset and rotation was sent with
    public List<int> Versions { get; } = [];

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
        Versions.Add(expectedVersion);

        return Task.FromResult(Results.Dequeue());
    }

    public Task<SettingResult> ResetAsync(
        string path, int expectedVersion, Caller by, CancellationToken cancellationToken)
    {
        Resets++;
        Versions.Add(expectedVersion);

        return Task.FromResult(Results.Dequeue());
    }

    public ISettingsTest? Test { get; set; }

    public ISettingsTest? FindTest(string path) => Test?.SettingPath == path ? Test : null;

    public bool CanRotate(string path) => Rotates;

    public async Task<RotatedSecret?> RotateAsync(
        string path, int expectedVersion, Caller by, CancellationToken cancellationToken)
    {
        var rotation = new TaskCompletionSource<string?>();
        Rotations.Add(rotation);
        Versions.Add(expectedVersion);

        return await rotation.Task is { } secret
            ? new RotatedSecret(secret, expectedVersion + 1)
            : null;
    }
}
