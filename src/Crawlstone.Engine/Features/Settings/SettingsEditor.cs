using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Settings;

public sealed class SettingsEditor(
    SettingsCatalog catalog, RuntimeSettings settings, StoredSettings stored,
    IEnumerable<ISecretRotation> rotations, IEnumerable<ISettingsTest> tests)
    : ISettingsEditor
{
    public IReadOnlyList<SettingsSection> Sections => catalog.Sections;

    public async Task<IReadOnlyList<SettingState>> ListAsync(CancellationToken cancellationToken)
    {
        await stored.ReloadAsync(cancellationToken);

        return [.. Sections.SelectMany(settings.List)];
    }

    public Task<SettingResult> ChangeAsync(
        string path, string value, int expectedVersion, Caller by, CancellationToken cancellationToken) =>
        settings.ChangeAsync(path, value, expectedVersion, by, cancellationToken);

    public Task<SettingResult> ResetAsync(
        string path, int expectedVersion, Caller by, CancellationToken cancellationToken) =>
        settings.ResetAsync(path, expectedVersion, by, cancellationToken);

    public ISettingsTest? FindTest(string path) => tests.FirstOrDefault(test => test.SettingPath == path);

    public bool CanRotate(string path) => rotations.Any(rotation => rotation.SettingPath == path);

    public Task<RotatedSecret?> RotateAsync(
        string path, int expectedVersion, Caller by, CancellationToken cancellationToken) =>
        rotations
            .Single(rotation => rotation.SettingPath == path)
            .RotateAsync(expectedVersion, by, cancellationToken);
}
