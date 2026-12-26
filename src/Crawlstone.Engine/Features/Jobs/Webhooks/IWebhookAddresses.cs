namespace Crawlstone.Engine.Features.Jobs.Webhooks;

/// <summary>
/// Checks whether a webhook may go to an address, before a job starts.
/// </summary>
public interface IWebhookAddresses
{
    /// <summary>
    /// Refuses an address that no delivery may go to.
    /// One whose host isn't found is no refusal: it may be there later.
    /// </summary>
    Task EnsureAllowedAsync(Uri url, CancellationToken cancellationToken);
}
