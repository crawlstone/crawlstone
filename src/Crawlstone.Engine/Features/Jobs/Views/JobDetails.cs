using System.Text.Json;

namespace Crawlstone.Engine.Features.Jobs.Views;

/// <summary>A job as its page shows it: what was asked, how far it is and how it ended.</summary>
public sealed record JobDetails
{
    public required Guid Id { get; init; }

    public required JobKind Kind { get; init; }

    public required JobStatus Status { get; init; }

    public Uri? Url { get; init; }

    public string? Host { get; init; }

    // Without its secrets
    public required JsonElement Request { get; init; }

    public string? StartedBy { get; init; }

    public bool StartedWithKey { get; init; }

    public required DateTimeOffset StartedAt { get; init; }

    public DateTimeOffset? FinishedAt { get; init; }

    public DateTimeOffset? ExpiresAt { get; init; }

    public bool IsExpired { get; init; }

    public string? Error { get; init; }

    public string? CancelledBy { get; init; }

    public int Total { get; init; }

    public int Completed { get; init; }

    public int Failed { get; init; }

    public int Skipped { get; init; }

    // What its starter should know of its pages, a sentence each
    public IReadOnlyList<string> Warnings { get; init; } = [];

    public bool HasWebhook { get; init; }

    // As jobs of Firecrawl's clients do
    public bool TellsWebhookOfCancel { get; init; }

    // How long results stay readable after the end
    public TimeSpan KeptFor { get; init; }

    public bool IsRunning => Status is JobStatus.Running;

    public int ToGo => Math.Max(Total - Completed - Failed, 0);
}
