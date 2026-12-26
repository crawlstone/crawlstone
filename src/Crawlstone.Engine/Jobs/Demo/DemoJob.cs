using Crawlstone.Engine.Jobs.ValueObjects;

namespace Crawlstone.Engine.Jobs.Demo;

// One job of the demo data: how it ended or stands, and how many of its pages are where
internal sealed record DemoJob
{
    // The order of the start as well, so the newest job has the greatest id
    public required int Number { get; init; }

    public Guid Id => new(Number, 0x0521, 0x4001, 0x80, 0, 0, 0, 0, 0, 0, 1);

    public required JobKind Kind { get; init; }

    public JobStatus Status { get; init; } = JobStatus.Completed;

    // Where a crawl starts, or the first page of a batch
    public required Uri Address { get; init; }

    public required int MinutesAgo { get; init; }

    public int Completed { get; init; }

    public int Failed { get; init; }

    public int Skipped { get; init; }

    public int Cancelled { get; init; }

    // Of the completed ones, on another site and so without the actions of the job, which has some then
    public int WithoutActions { get; init; }

    // Still waiting or being fetched
    public int Open { get; init; }

    public bool IsExpired { get; init; }

    public bool HasWebhook { get; init; }

    // Why a failed job came to nothing
    public string? Error { get; init; }

    // A member of the dashboard, else one of the demo keys
    public string? Key { get; init; }

    public int Total => Completed + Failed + Cancelled + Open;
}
