using Flint.Features.Settings;
using Flint.Features.Settings.Pages;
using Flint.Infrastructure.Callers;
using Flint.Infrastructure.Settings;

namespace Flint.Tests.Features.Settings.Support;

// Only what the page reads: a failure or an answer still on its way
public sealed class StubSettingsEditor : ISettingsEditor
{
    public Exception? Failure { get; set; }

    public bool Holds { get; set; }

    public IReadOnlyList<SettingsSection> Sections { get; } = [];

    public Task<IReadOnlyList<SettingState>> ListAsync(CancellationToken cancellationToken)
    {
        if (Holds) return new TaskCompletionSource<IReadOnlyList<SettingState>>().Task;

        return Failure is null
            ? Task.FromResult<IReadOnlyList<SettingState>>([])
            : Task.FromException<IReadOnlyList<SettingState>>(Failure);
    }

    public Task<SettingResult> ChangeAsync(
        string path, string value, int expectedVersion, Caller by, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<SettingResult> ResetAsync(
        string path, int expectedVersion, Caller by, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public bool CanRotate(string path) => false;

    public Task<string?> RotateAsync(int expectedVersion, Caller by, CancellationToken cancellationToken) =>
        throw new NotSupportedException();
}
