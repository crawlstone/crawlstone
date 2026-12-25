namespace Crawlstone.Engine.Features.Settings;

/// <summary>Tries out what a section names, which the feature that uses it registers.</summary>
public interface ISettingsTest
{
    /// <summary>The section whose form offers the test.</summary>
    string Section { get; }

    /// <summary>What is tried, as the button names it ("model").</summary>
    string Name { get; }

    /// <summary>Whether the saved settings name enough to try.</summary>
    bool IsReady { get; }

    /// <summary>Tries the saved settings; only a cancelled token throws.</summary>
    Task<SettingsTestResult> RunAsync(CancellationToken cancellationToken);
}
