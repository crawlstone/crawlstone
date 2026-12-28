using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Settings.Storage;

namespace Crawlstone.Engine.Settings.Changes;

public sealed class LoadedSettings(int revision, IReadOnlyList<StoredSection> sections)
{
    private readonly int _revision = revision;

    public IReadOnlyList<StoredSection> Sections { get; } = sections;

    /// <summary>
    /// The values of the sections in force, by configuration key.
    /// </summary>
    public IReadOnlyDictionary<string, string?> Published =>
        Sections
            .Where(section => section.IsInForce)
            .SelectMany(section => section.Values)
            .ToDictionary(entry => entry.Key, entry => (string?)entry.Value);

    // The same revision differs once the key of a secret arrives late, or the configuration beside it changes
    public bool IsSameAs(LoadedSettings other) =>
        _revision == other._revision
        && Sections
            .Select(section => section.Problem)
            .SequenceEqual(other.Sections.Select(section => section.Problem));
}
