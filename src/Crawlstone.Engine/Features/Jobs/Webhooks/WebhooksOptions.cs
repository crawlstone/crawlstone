namespace Crawlstone.Engine.Features.Jobs.Webhooks;

/// <summary>
/// The settings of the webhooks of jobs.
/// </summary>
public sealed class WebhooksOptions
{
    public const string Section = "Crawlstone:Webhooks";

    /// <summary>
    /// The secret that signs every delivery; without one the deliveries wait, and are given up after 12 hours.
    /// </summary>
    public string SigningSecret { get; set; } = "";

    /// <summary>
    /// Whether a webhook may go to an address without encryption.
    /// </summary>
    public bool AllowHttp { get; set; } = true;
}
