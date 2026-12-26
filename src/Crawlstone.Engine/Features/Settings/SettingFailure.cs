namespace Crawlstone.Engine.Features.Settings;

/// <summary>
/// Why a setting refused its value.
/// </summary>
/// <param name="Name">The name of the refused setting.</param>
/// <param name="Message">A sentence that says why and never quotes the value.</param>
public sealed record SettingFailure(string Name, string Message);
