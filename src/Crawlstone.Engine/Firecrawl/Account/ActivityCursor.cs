using Crawlstone.Engine.Firecrawl.Requests;

namespace Crawlstone.Engine.Firecrawl.Account;

// Where the next part goes on in the request log and in the jobs; null is the newest of the two
internal sealed record ActivityCursor(string? InLog, Guid? InJobs)
{
    private const char Separator = '~';

    public static ActivityCursor Of(string? sent)
    {
        if (string.IsNullOrEmpty(sent)) return new ActivityCursor(null, null);
        if (sent.Split(Separator) is not [var log, var jobs]) throw Unreadable();

        Guid? job = Guid.TryParseExact(jobs, "N", out var id)
            ? id
            : null;
        if (job is null && jobs.Length > 0) throw Unreadable();

        return new ActivityCursor(log.Length > 0 ? log : null, job);
    }

    public override string ToString() => $"{InLog}{Separator}{InJobs:N}";

    private static Exception Unreadable() =>
        CompatRefusals.Of("cursor", "Send the `cursor` of the answer before.");
}
