using Flint.Features.Jobs.Webhooks;
using Flint.Infrastructure.Callers;
using Flint.Infrastructure.Settings;

namespace Flint.Features.Settings.Pages;

public sealed class SettingsEditor(
    SettingsCatalog catalog, RuntimeSettings settings, StoredSettings stored, WebhookSecret webhookSecret)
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

    public bool CanRotate(string path) => path == WebhookSecret.Path;

    public Task<string?> RotateAsync(int expectedVersion, Caller by, CancellationToken cancellationToken) =>
        webhookSecret.RotateAsync(expectedVersion, by, cancellationToken);
}
