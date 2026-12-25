using Crawlstone.Engine.Infrastructure.Callers;
using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Settings;

/// <summary>What reads and changes the stored settings. Code that only uses one takes `IOptionsMonitor`.</summary>
public interface ISettingsEditor
{
    IReadOnlyList<EditableSection> Sections { get; }

    /// <summary>The section as the database holds it now; throws when it can't be read.</summary>
    Task<SectionState> ReadAsync(EditableSection section, CancellationToken cancellationToken);

    /// <summary>
    /// Stores the values by setting name, null for the configured one, unless the section changed since
    /// `expectedRevision` or refuses them. They are in force when the task completes.
    /// </summary>
    Task<SaveResult> SaveAsync(
        EditableSection section, IReadOnlyDictionary<string, string?> values, int expectedRevision, Caller by,
        CancellationToken cancellationToken);
}
