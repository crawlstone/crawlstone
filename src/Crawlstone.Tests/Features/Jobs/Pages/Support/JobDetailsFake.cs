using System.Text.Json;
using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Features.Jobs.Views;

namespace Crawlstone.Tests.Features.Jobs.Pages.Support;

// Jobs as the page is handed them
public static class JobDetailsFake
{
    public static DateTimeOffset Start { get; } = new(2026, 11, 2, 11, 55, 0, TimeSpan.Zero);

    public static JobDetails Running(JobKind kind) =>
        new()
        {
            Id = new Guid("0194e000-0000-7000-8000-000000000001"),
            Kind = kind,
            Status = JobStatus.Running,
            Url = kind is JobKind.Crawl ? new Uri("https://docs.example/guides") : null,
            Host = kind is JobKind.Crawl ? "docs.example" : "shop.example",
            Request = JsonSerializer.SerializeToElement(new { }),
            StartedBy = "Anna Gruber",
            StartedAt = Start,
            KeptFor = TimeSpan.FromHours(24)
        };

    public static JobDetails Ended(JobStatus status, JobKind kind = JobKind.Crawl) =>
        Running(kind) with
        {
            Status = status,
            FinishedAt = Start + TimeSpan.FromSeconds(192),
            ExpiresAt = Start + TimeSpan.FromHours(24)
        };
}
