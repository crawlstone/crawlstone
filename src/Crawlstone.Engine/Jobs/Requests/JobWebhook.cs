using System.Text;
using System.Text.Json.Serialization;
using Crawlstone.Engine.Infrastructure.Urls;
using Crawlstone.Engine.Jobs.Webhooks;
using Crawlstone.Engine.Scrape.Requests;
using FluentValidation;

namespace Crawlstone.Engine.Jobs.Requests;

/// <summary>
/// Where a job reports its events to.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record JobWebhook
{
    /// <summary>
    /// The address every delivery is posted to.
    /// </summary>
    public required Uri Url { get; init; }

    /// <summary>
    /// Headers sent with every delivery.
    /// </summary>
    public IReadOnlyDictionary<string, string> Headers { get; init; } = new Dictionary<string, string>();

    /// <summary>
    /// Values of the caller's own, sent back in the body of every delivery.
    /// </summary>
    public IReadOnlyDictionary<string, string> Metadata { get; init; } = new Dictionary<string, string>();

    /// <summary>
    /// The events to deliver, all of them by default.
    /// </summary>
    public IReadOnlyList<WebhookEvent> Events { get; init; } = Enum.GetValues<WebhookEvent>();
}

/// <summary>
/// The rules of a webhook, of which a refusal names the first broken one.
/// No message quotes a value, which may be a secret.
/// </summary>
public sealed class JobWebhookValidator : AbstractValidator<JobWebhook>
{
    private const int MaxUrlLength = 4_096;

    private const int MaxMetadataBytes = 8 * 1_024;

    public JobWebhookValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(webhook => webhook.Url)
            .Must(url => url is { IsAbsoluteUri: true, HasReadableHost: true })
            .WithMessage("The URL is not a web address.")
            .Must(url => url.AbsoluteUri.Length <= MaxUrlLength)
            .WithMessage($"The URL can have up to {MaxUrlLength} characters.")
            .Must(url => url.UserInfo.Length == 0)
            .WithMessage("The URL can't hold a user name or password. Send an Authorization header.")
            .Must(TargetUrl.IsWeb)
            .WithMessage("Only http and https addresses can receive a webhook.");

        RuleFor(webhook => webhook.Headers)
            .HasNoProblem(HeaderRules.ProblemOf)
            .HasNoProblem(ReservedProblemOf);

        RuleFor(webhook => webhook.Metadata)
            .Must(metadata => metadata.Values.All(value => value is not null))
            .WithMessage("A value can't be null.")
            .Must(metadata => metadata.Sum(SizeOf) <= MaxMetadataBytes)
            .WithMessage($"The metadata can have up to {MaxMetadataBytes / 1_024} KB.");

        RuleFor(webhook => webhook.Events)
            .NotEmpty()
            .WithMessage("At least one event is needed.");
    }

    // They describe the body and who sent it
    private static string? ReservedProblemOf(IReadOnlyDictionary<string, string> headers) =>
        headers.Keys.FirstOrDefault(IsReserved) is { } reserved
            ? $"Crawlstone sets `{reserved}` itself."
            : null;

    private static bool IsReserved(string name) =>
        name.StartsWith("Content-", StringComparison.OrdinalIgnoreCase)
        || name.StartsWith("X-Crawlstone-", StringComparison.OrdinalIgnoreCase)
        || name.StartsWith("X-Firecrawl-", StringComparison.OrdinalIgnoreCase);

    private static int SizeOf(KeyValuePair<string, string> entry) =>
        Encoding.UTF8.GetByteCount(entry.Key) + Encoding.UTF8.GetByteCount(entry.Value);
}
