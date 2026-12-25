namespace Crawlstone.Engine.Features.Settings;

/// <summary>Why a setting refused its value, in a sentence that never quotes it.</summary>
public sealed record SettingFailure(string Name, string Message);
