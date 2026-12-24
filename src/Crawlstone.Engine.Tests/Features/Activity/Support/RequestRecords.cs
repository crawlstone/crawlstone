using Crawlstone.Engine.Features.Activity;
using Crawlstone.Engine.Infrastructure.Callers;

namespace Crawlstone.Engine.Tests.Features.Activity.Support;

// Records as a request leaves them
public static class RequestRecords
{
    private static readonly DateTimeOffset At = new(2026, 11, 2, 8, 0, 0, TimeSpan.Zero);

    private static readonly IReadOnlyList<string> NoWarnings = [];

    // The id holds the number, so two of one number are the same record
    public static RequestRecord Numbered(int number) => WithId(new Guid(number, 0, 0, new byte[8]));

    public static RequestRecord WithId(Guid id) =>
        new()
        {
            Id = id,
            Kind = RequestKind.Scrape,
            At = At,
            DurationMs = 12,
            Outcome = RequestOutcome.Succeeded,
            CallerKind = CallerKind.User,
            CallerName = "Anna Gruber",
            Warnings = NoWarnings
        };
}
