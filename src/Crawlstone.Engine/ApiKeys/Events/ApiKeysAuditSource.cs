using System.Globalization;
using Crawlstone.Engine.ApiKeys.Projections;
using Crawlstone.Engine.Audit;
using Crawlstone.Engine.Audit.Entries;
using JasperFx.Events;
using Marten;

namespace Crawlstone.Engine.ApiKeys.Events;

/// <summary>
/// Tells the audit log every change of a key, never a secret or its hash.
/// </summary>
public sealed class ApiKeysAuditSource : IAuditSource
{
    public string Area => "API keys";

    public IReadOnlyCollection<Type> Events { get; } =
    [
        typeof(ApiKeyIssued),
        typeof(ApiKeyRenamed),
        typeof(ApiKeyLimitChanged),
        typeof(ApiKeyRotated),
        typeof(ApiKeyRevoked)
    ];

    public async ValueTask<AuditNote> DescribeAsync(
        IEvent audited, IQuerySession session, CancellationToken cancellationToken)
    {
        if (audited.Data is ApiKeyIssued issued) return IssuedNote(issued);
        if (audited.Data is ApiKeyRenamed renamed) return RenamedNote(renamed);

        // The other events don't repeat the name: the key before this one has it, also in a rebuild years later
        var key = await session.Events.AggregateStreamAsync<ApiKey>(
                audited.StreamId, version: audited.Version - 1, token: cancellationToken)
            ?? await session.LoadAsync<ApiKey>(audited.StreamId, cancellationToken);

        return NoteOf(audited.Data, key?.Name ?? "that is gone");
    }

    private static AuditNote NoteOf(object data, string name) =>
        data switch
        {
            ApiKeyLimitChanged changed => new(
                $"changed the limit of the key {name}",
                [new AuditChange("Limit", TextOf(changed.OldLimit), TextOf(changed.NewLimit))]),

            ApiKeyRotated rotated => new(
                $"rotated the key {name}",
                [new AuditChange("Old key stops", null, TextOf(rotated.OldExpiresAt, "At once"))]),

            ApiKeyRevoked => new($"revoked the key {name}", []),

            _ => throw new ArgumentOutOfRangeException(nameof(data), data.GetType(), null)
        };

    private static AuditNote IssuedNote(ApiKeyIssued issued) =>
        new(
            $"issued the key {issued.Name}",
            [
                new AuditChange("Limit", null, TextOf(issued.RequestsPerMinute)),
                new AuditChange("Expires", null, TextOf(issued.ExpiresAt, "Never"))
            ]);

    private static AuditNote RenamedNote(ApiKeyRenamed renamed) =>
        new($"renamed the key {renamed.OldName}", [new AuditChange("Name", renamed.OldName, renamed.NewName)]);

    private static string TextOf(int? limit) =>
        limit is { } perMinute
            ? string.Create(CultureInfo.InvariantCulture, $"{perMinute} per minute")
            : "Default";

    private static string TextOf(DateTimeOffset? end, string withoutEnd) =>
        end is { } time
            ? time.UtcDateTime.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture)
            : withoutEnd;
}
