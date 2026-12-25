using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Settings;

/// <summary>A section as the dashboard shows it. A change sends back the `Revision` it was based on.</summary>
public sealed record SectionState(EditableSection Section, int Revision, IReadOnlyList<SettingState> Settings)
{
    // Whether the database holds a value of it, so that there is something to reset
    public bool IsStored { get; init; }

    public SettingProblem? Problem { get; init; }

    public DateTimeOffset? ChangedAt { get; init; }

    public string? ChangedBy { get; init; }
}
