using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Features.Jobs.Views;

namespace Crawlstone.Tests.Features.Jobs.Pages.Support;

public static class JobRows
{
    public static readonly DateTimeOffset Moment = new(2026, 11, 2, 11, 55, 0, TimeSpan.Zero);

    public static JobRow Crawl => new(
        Id: new Guid(1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1),
        Kind: JobKind.Crawl,
        Status: JobStatus.Running,
        Url: new Uri("https://docs.example/guide"),
        Host: "docs.example",
        Total: 128,
        Done: 74,
        Failed: 3,
        StartedAt: Moment,
        FinishedAt: null,
        ExpiresAt: null,
        StartedBy: "Price monitor");
}
