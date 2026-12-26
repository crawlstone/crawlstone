namespace Crawlstone.Engine.Features.Settings;

/// <summary>
/// What a settings test found.
/// </summary>
/// <param name="Works">Whether the test succeeded.</param>
/// <param name="Message">A sentence that quotes neither a key nor the service's own words.</param>
public sealed record SettingsTestResult(bool Works, string Message);
