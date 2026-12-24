using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Settings;

/// <summary>What the settings page reads and changes.</summary>
public interface ISettingsEditor
{
    IReadOnlyList<SettingsSection> Sections { get; }

    /// <summary>Every setting as the database holds it now; throws when it can't be read.</summary>
    Task<IReadOnlyList<SettingState>> ListAsync(CancellationToken cancellationToken);

    Task<SettingResult> ChangeAsync(
        string path, string value, int expectedVersion, Caller by, CancellationToken cancellationToken);

    Task<SettingResult> ResetAsync(string path, int expectedVersion, Caller by, CancellationToken cancellationToken);

    /// <summary>The test that stands under the setting, or null.</summary>
    ISettingsTest? FindTest(string path);

    // Whether Crawlstone can make a new value for the secret itself
    bool CanRotate(string path);

    /// <summary>The new secret, shown this once; null when the setting changed since `expectedVersion`.</summary>
    Task<RotatedSecret?> RotateAsync(string path, int expectedVersion, Caller by, CancellationToken cancellationToken);
}
