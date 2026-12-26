namespace Crawlstone.Engine.Jobs.Webhooks;

/// <summary>
/// The events of a job that a webhook can be told of.
/// </summary>
public enum WebhookEvent
{
    /// <summary>
    /// The job was started.
    /// </summary>
    Started,

    /// <summary>
    /// A page was completed or failed.
    /// </summary>
    Page,

    /// <summary>
    /// The job completed, or was cancelled for a Firecrawl client.
    /// </summary>
    Completed,

    /// <summary>
    /// The job failed.
    /// </summary>
    Failed
}
