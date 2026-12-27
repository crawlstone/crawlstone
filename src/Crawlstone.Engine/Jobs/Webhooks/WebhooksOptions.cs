namespace Crawlstone.Engine.Jobs.Webhooks;

/// <summary>
/// The settings of the webhooks of jobs.
/// </summary>
public sealed class WebhooksOptions
{
    public const string Section = "Webhooks";

    /// <summary>
    /// The secret that signs every delivery; without one the deliveries wait, and are given up after 12 hours.
    /// </summary>
    public string SigningSecret { get; set; } = "";

    /// <summary>
    /// Whether a webhook may go to an address without encryption.
    /// </summary>
    public bool AllowHttp { get; set; } = true;

    /// <summary>
    /// Whether the webhooks of a job that an API key started are signed with that key's own secret,
    /// <see cref="WebhookSecret.Of(Guid)"/>.
    /// </summary>
    public bool SecretPerKey { get; set; }
}
