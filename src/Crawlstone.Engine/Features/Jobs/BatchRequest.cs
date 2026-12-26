using System.Text.Json.Serialization;
using Crawlstone.Engine.Features.Jobs.Requests;
using Crawlstone.Engine.Features.Scraping;
using FluentValidation;

namespace Crawlstone.Engine.Features.Jobs;

/// <summary>
/// A scrape of many addresses as one job.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BatchRequest : IJobRequest
{
    /// <summary>
    /// The addresses to scrape, as sent.
    /// </summary>
    public required IReadOnlyList<string> Urls { get; init; }

    /// <summary>
    /// Whether to leave invalid addresses out instead of refusing the batch.
    /// </summary>
    public bool IgnoreInvalidUrls { get; init; }

    /// <summary>
    /// How many pages run at once, <c>null</c> for the configured default.
    /// </summary>
    public int? Concurrency { get; init; }

    /// <summary>
    /// How every page is scraped.
    /// </summary>
    public ScrapeOptions Scrape { get; init; } = new();

    /// <summary>
    /// Where the job reports to, <c>null</c> for no webhook.
    /// </summary>
    public JobWebhook? Webhook { get; init; }
}

/// <summary>
/// The rules of a batch apart from its addresses, of which a refusal names the first broken one.
/// </summary>
public sealed class BatchRequestValidator : AbstractValidator<BatchRequest>
{
    public const int MaxUrls = 10_000;

    public BatchRequestValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;

        RuleFor(request => request.Urls)
            .Must(urls => urls.Count is > 0 and <= MaxUrls)
            .WithMessage($"A batch takes 1 to {MaxUrls} URLs.");

        Include(new JobRequestValidator());
    }
}
