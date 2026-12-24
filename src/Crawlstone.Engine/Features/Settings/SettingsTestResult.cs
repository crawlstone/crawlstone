namespace Crawlstone.Engine.Features.Settings;

/// <summary>What a test found, as a sentence that quotes neither a key nor the service's own words.</summary>
public sealed record SettingsTestResult(bool Works, string Message);
