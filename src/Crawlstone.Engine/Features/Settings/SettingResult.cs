namespace Crawlstone.Engine.Features.Settings;

/// <summary>What became of a change, with the setting as it is now and why it was refused.</summary>
public sealed record SettingResult(SettingOutcome Outcome, SettingState State, IReadOnlyList<string> Problems)
{
    /// <summary>The version this change got, when it was saved; `State` may hold a later one already.</summary>
    public int? SavedVersion { get; init; }
}
