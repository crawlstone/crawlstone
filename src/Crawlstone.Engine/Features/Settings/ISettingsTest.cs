namespace Crawlstone.Engine.Features.Settings;

/// <summary>Tries out what a setting names, a service or its key, which the feature that uses it registers.</summary>
public interface ISettingsTest
{
    /// <summary>The setting whose row offers the test.</summary>
    string SettingPath { get; }

    /// <summary>What is tried, as the button names it ("Brave").</summary>
    string Name { get; }

    /// <summary>Whether the saved settings name enough to try.</summary>
    bool IsReady { get; }

    /// <summary>Tries the saved settings; only a cancelled token throws.</summary>
    Task<SettingsTestResult> RunAsync(CancellationToken cancellationToken);
}
