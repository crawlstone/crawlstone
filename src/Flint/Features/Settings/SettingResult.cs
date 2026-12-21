namespace Flint.Features.Settings;

/// <summary>What became of a change, with the setting as it is now and why it was refused.</summary>
public sealed record SettingResult(SettingOutcome Outcome, SettingState State, IReadOnlyList<string> Problems);
