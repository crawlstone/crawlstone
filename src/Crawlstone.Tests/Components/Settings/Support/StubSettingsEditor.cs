using Crawlstone.Engine.Common.Settings;
using Crawlstone.Engine.Security.Callers;
using Crawlstone.Engine.Settings;
using Crawlstone.Engine.Settings.Results;

namespace Crawlstone.Tests.Components.Settings.Support;

// Holds what a page asked for, and answers a save as its test says
public sealed class StubSettingsEditor : ISettingsEditor
{
    public const string Name = "Sample";

    public static EditableSection Section { get; } = new(
        Name,
        "Sample",
        [
            new("Address", "Address", "Where it answers."),
            new("ApiKey", "API key", "The key.", IsSecret: true)
        ]);

    public Exception? Failure { get; set; }

    public bool Holds { get; set; }

    public SectionState State { get; set; } = StateAt(revision: 1);

    // What saves answer, in the order asked
    public Queue<SaveResult> Results { get; } = [];

    public List<(IReadOnlyDictionary<string, string?> Values, int Revision)> Saves { get; } = [];

    public IReadOnlyList<EditableSection> Sections { get; } = [Section];

    public static SectionState StateAt(int revision, string address = "https://one.example/") =>
        new(
            Section,
            revision,
            [
                new(Section.Settings[0], address, IsSet: true),
                new(Section.Settings[1], Value: null, IsSet: true)
            ])
        {
            IsStored = true,
            ChangedBy = "Max Moser"
        };

    public Task<SectionState> ReadAsync(EditableSection section, CancellationToken cancellationToken)
    {
        if (Holds) return new TaskCompletionSource<SectionState>().Task;

        return Failure is null
            ? Task.FromResult(State)
            : Task.FromException<SectionState>(Failure);
    }

    public Task<SaveResult> SaveAsync(
        EditableSection section, IReadOnlyDictionary<string, string?> values, int expectedRevision, Caller by,
        CancellationToken cancellationToken)
    {
        Saves.Add((values, expectedRevision));

        return Task.FromResult(Results.Dequeue());
    }
}
