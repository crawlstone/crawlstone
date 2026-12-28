namespace Crawlstone.Engine.Infrastructure.Settings;

/// <summary>
/// One of the values a setting can have.
/// </summary>
/// <param name="Value">The name of the enum's member, which is what is stored.</param>
/// <param name="Label">What the dashboard and the audit log call it.</param>
public sealed record SettingChoice(string Value, string Label);
