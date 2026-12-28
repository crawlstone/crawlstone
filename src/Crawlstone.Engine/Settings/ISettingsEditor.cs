using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Settings.Results;

namespace Crawlstone.Engine.Settings;

/// <summary>
/// Reads and changes the stored settings.
/// Code that only uses a setting takes <c>IOptionsMonitor</c>.
/// </summary>
public interface ISettingsEditor
{
    /// <summary>
    /// The sections the dashboard can edit.
    /// </summary>
    IReadOnlyList<EditableSection> Sections { get; }

    /// <summary>
    /// Reads the section as the database holds it now.
    /// Throws when the database can't be read.
    /// </summary>
    Task<SectionState> ReadAsync(EditableSection section, CancellationToken cancellationToken);

    /// <summary>
    /// Stores a section's values, unless it changed since <paramref name="expectedRevision"/> or refuses them.
    /// Stored values are in force when the task completes.
    /// </summary>
    /// <param name="section">The section to change.</param>
    /// <param name="values">
    /// The new values by setting name, <c>null</c> to go back to the configured value.
    /// </param>
    /// <param name="expectedRevision">The revision of the section the caller saw.</param>
    /// <param name="by">Who asked for the change.</param>
    /// <param name="cancellationToken">Cancels the save.</param>
    /// <returns>What became of the change.</returns>
    Task<SaveResult> SaveAsync(
        EditableSection section, IReadOnlyDictionary<string, string?> values, int expectedRevision, Caller by,
        CancellationToken cancellationToken);
}
