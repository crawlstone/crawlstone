namespace Crawlstone.Engine.Features.Jobs.Views;

/// <summary>What starting a job again would do, or why it can't.</summary>
public sealed record RunAgainPlan
{
    public string? Problem { get; init; }

    public JobKind Kind { get; init; }

    public Uri? Url { get; init; }

    public int Addresses { get; init; }

    public bool SendsHeaders { get; init; }

    public bool RunsActions { get; init; }

    public bool HasWebhook { get; init; }

    public static RunAgainPlan Impossible(string problem) => new() { Problem = problem };
}
