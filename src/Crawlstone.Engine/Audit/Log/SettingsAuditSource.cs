using Crawlstone.Engine.Audit.Entries;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Settings.Events;
using JasperFx.Events;
using Marten;

namespace Crawlstone.Engine.Audit.Log;

// Here and not in Settings, which every feature may name and which therefore names none
public sealed class SettingsAuditSource(IEnumerable<EditableSection> sections) : IAuditSource
{
    public string Area => "Settings";

    public IReadOnlyCollection<Type> Events { get; } = [typeof(SettingChanged), typeof(SettingReset)];

    public ValueTask<AuditNote> DescribeAsync(
        IEvent audited, IQuerySession session, CancellationToken cancellationToken) =>
        ValueTask.FromResult(NoteOf(audited.Data));

    private AuditNote NoteOf(object data) =>
        data switch
        {
            SettingChanged { IsSecret: true } changed => SecretNote("changed", changed.Path),
            SettingReset { IsSecret: true } reset => SecretNote("reset", reset.Path),
            SettingChanged changed => ValueNote("changed", changed.Path, changed.OldValue, changed.NewValue),
            SettingReset reset => ValueNote("reset", reset.Path, reset.OldValue, reset.NewValue),
            _ => throw new ArgumentOutOfRangeException(nameof(data), data.GetType(), null)
        };

    // The values stay out, the new one's ciphertext included
    private AuditNote SecretNote(string verb, string path) =>
        new($"{verb} {NameOf(path)}", [new AuditChange(LabelOf(path), null, null, IsSecret: true)]);

    private AuditNote ValueNote(string verb, string path, string? oldValue, string? newValue)
    {
        var change = new AuditChange(LabelOf(path), InWords(path, oldValue), InWords(path, newValue));
        return new($"{verb} {NameOf(path)}", [change]);
    }

    private string NameOf(string path) =>
        Find(path) is { } found
            ? $"{found.Section.Title} › {found.Setting.Label}"
            : path;

    // The path where a later release dropped the setting and the log is built again
    private string LabelOf(string path) => Find(path)?.Setting.Label ?? path;

    private string? InWords(string path, string? value) =>
        value is null
            ? null
            : Find(path)?.Setting.InWords(value) ?? value;

    private (EditableSection Section, EditableSetting Setting)? Find(string path)
    {
        foreach (var section in sections)
        {
            var setting = section.Settings.FirstOrDefault(setting => section.PathOf(setting) == path);
            if (setting is not null) return (section, setting);
        }

        return null;
    }
}
