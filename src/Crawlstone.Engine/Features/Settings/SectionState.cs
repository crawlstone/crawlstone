using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Settings;

/// <summary>
/// A settings section as the dashboard shows it.
/// </summary>
/// <param name="Section">The section and the settings it declares.</param>
/// <param name="Revision">
/// The revision a change sends back; it is refused when the section changed meanwhile.
/// </param>
/// <param name="Settings">The section's settings with their current values.</param>
public sealed record SectionState(EditableSection Section, int Revision, IReadOnlyList<SettingState> Settings)
{
    /// <summary>
    /// Whether the database holds a value of the section, so that there is something to reset.
    /// </summary>
    public bool IsStored { get; init; }

    /// <summary>
    /// Why the stored values are not in force, <c>null</c> when nothing is wrong with them.
    /// </summary>
    public SettingProblem? Problem { get; init; }

    /// <summary>
    /// When a setting of the section last changed, <c>null</c> when none ever did.
    /// </summary>
    public DateTimeOffset? ChangedAt { get; init; }

    /// <summary>
    /// Who made that last change, <c>null</c> when unknown.
    /// </summary>
    public string? ChangedBy { get; init; }
}
