using Crawlstone.Engine.Settings.Results;

namespace Crawlstone.Engine.Settings;

/// <summary>
/// Tests the service that a settings section names.
/// The feature that uses the section registers the implementation.
/// </summary>
public interface ISettingsTest
{
    /// <summary>
    /// The settings section whose form offers the test.
    /// </summary>
    string Section { get; }

    /// <summary>
    /// What is tested, as the button names it, such as <c>model</c>.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Whether the saved settings name enough to run the test.
    /// </summary>
    bool IsReady { get; }

    /// <summary>
    /// Tests the saved settings.
    /// It throws only when <paramref name="cancellationToken"/> is cancelled.
    /// </summary>
    Task<SettingsTestResult> RunAsync(CancellationToken cancellationToken);
}
