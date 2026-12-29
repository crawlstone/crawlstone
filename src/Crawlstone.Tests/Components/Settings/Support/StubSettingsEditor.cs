using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Infrastructure.Settings;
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

    // What the next reads fail with, one each
    public Queue<Exception> NextFailures { get; } = [];

    public bool Holds { get; set; }

    public SectionState State { get; set; } = StateAt(revision: 1);

    // What saves answer, in the order asked
    public Queue<SaveResult> Results { get; } = [];

    public List<(IReadOnlyDictionary<string, string?> Values, int Revision)> Saves { get; } = [];

    // Other sections beside the one of the state, which hold nothing
    public IReadOnlyList<EditableSection> Others { get; set; } = [];

    public IReadOnlyList<EditableSection> Sections => [Section, .. Others];

    public static SectionState StateAt(int revision, string address = "https://one.example/") =>
        new(Section, revision, [new(Section.Settings[0], address, IsSet: true), SecretState()])
        {
            IsStored = true,
            ChangedBy = "Max Moser"
        };

    private static SettingState SecretState() =>
        new(Section.Settings[1], Value: null, IsSet: true)
        {
            Kind = SettingKind.Secret
        };

    public Task<SectionState> ReadAsync(EditableSection section, CancellationToken cancellationToken)
    {
        if (Holds) return new TaskCompletionSource<SectionState>().Task;

        if (NextFailures.TryDequeue(out var next)) return Task.FromException<SectionState>(next);

        if (Failure is not null) return Task.FromException<SectionState>(Failure);

        var state = section == Section
            ? State
            : new SectionState(section, 0, []);

        return Task.FromResult(state);
    }

    public Task<SaveResult> SaveAsync(
        EditableSection section, IReadOnlyDictionary<string, string?> values, int expectedRevision, Caller by,
        CancellationToken cancellationToken)
    {
        Saves.Add((values, expectedRevision));

        return Task.FromResult(Results.Dequeue());
    }
}
