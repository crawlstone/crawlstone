namespace Crawlstone.Engine.Features.Settings;

/// <summary>
/// The result of saving a settings section.
/// </summary>
/// <param name="Outcome">What became of the change.</param>
/// <param name="Revision">The section's revision after the change.</param>
/// <param name="Failures">
/// Why values were refused, empty unless the outcome is <see cref="SettingOutcome.Refused"/>.
/// </param>
public sealed record SaveResult(SettingOutcome Outcome, int Revision, IReadOnlyList<SettingFailure> Failures);
