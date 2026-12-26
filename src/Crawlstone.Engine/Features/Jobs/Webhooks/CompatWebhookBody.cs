namespace Crawlstone.Engine.Features.Jobs.Webhooks;

/// <summary>
/// The body a webhook receives for a job of the Firecrawl compatible API.
/// </summary>
/// <param name="Success"><c>false</c> only for a page that failed.</param>
/// <param name="Type">
/// The event, such as <c>crawl.page</c> or <c>batch_scrape.completed</c>; a failed job says <c>completed</c>.
/// </param>
/// <param name="Id">The job the event is about.</param>
/// <param name="WebhookId">Id of the delivery, the same for each try.</param>
/// <param name="Data">The document of the page for a page event, otherwise empty.</param>
/// <param name="Metadata">The metadata of the webhook as the caller sent it.</param>
/// <param name="Error">Why the page failed, <c>null</c> otherwise.</param>
public sealed record CompatWebhookBody(
    bool Success,
    string Type,
    Guid Id,
    Guid WebhookId,
    IReadOnlyList<object> Data,
    IReadOnlyDictionary<string, string> Metadata,
    string? Error
);
