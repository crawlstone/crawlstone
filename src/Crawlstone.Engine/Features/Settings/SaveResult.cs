namespace Crawlstone.Engine.Features.Settings;

/// <summary>What became of a change, with the section's revision after it.</summary>
public sealed record SaveResult(SettingOutcome Outcome, int Revision, IReadOnlyList<SettingFailure> Failures);
