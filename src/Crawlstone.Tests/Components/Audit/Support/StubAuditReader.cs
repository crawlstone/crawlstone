using Crawlstone.Engine.Audit;
using Crawlstone.Engine.Audit.Entries;

namespace Crawlstone.Tests.Components.Audit.Support;

// The audit log a test sets: its entries in pages, a failure or an answer still on its way
public sealed class StubAuditReader : IAuditReader
{
    public List<AuditEntry> Entries { get; } = [];

    public List<AuditFilter> Asked { get; } = [];

    public Exception? Failure { get; set; }

    public bool Holds { get; set; }

    public List<string> Actors { get; } = [];

    // The answer to who is in the log, in place of the names above
    public Task<IReadOnlyList<string>>? ActorsAnswer { get; set; }

    public IReadOnlyList<string> Areas { get; } = ["API keys", "Settings"];

    public Task<IReadOnlyList<string>> ListActorsAsync(CancellationToken cancellationToken) =>
        ActorsAnswer ?? Task.FromResult<IReadOnlyList<string>>([.. Actors]);

    public Task<IReadOnlyList<AuditEntry>> ListAsync(
        AuditFilter filter, AuditEntry? after, int count, CancellationToken cancellationToken)
    {
        Asked.Add(filter);
        if (Holds) return new TaskCompletionSource<IReadOnlyList<AuditEntry>>().Task;
        if (Failure is not null) return Task.FromException<IReadOnlyList<AuditEntry>>(Failure);

        var skipped = after is null ? 0 : Entries.IndexOf(after) + 1;

        return Task.FromResult<IReadOnlyList<AuditEntry>>([.. Entries.Skip(skipped).Take(count)]);
    }
}
