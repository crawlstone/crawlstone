namespace Crawlstone.Engine.Features.ApiKeys;

/// <summary>
/// The limits on what callers send, the settings <c>Crawlstone:Limits</c>.
/// </summary>
public sealed class LimitsOptions
{
    /// <summary>
    /// The configuration section of these options.
    /// </summary>
    public const string Section = "Crawlstone:Limits";

    /// <summary>
    /// How many requests a key without a limit of its own may send per minute.
    /// </summary>
    public int RequestsPerMinute { get; set; } = 300;

    /// <summary>
    /// How often per minute a key may ask how a job is doing, on top of its other requests.
    /// </summary>
    public int StatusRequestsPerMinute { get; set; } = 1_500;

    /// <summary>
    /// How many scrapes callers wait for run at the same time.
    /// </summary>
    public int ConcurrentScrapes { get; set; } = 16;

    /// <summary>
    /// How many more scrapes wait for their turn before one is refused.
    /// </summary>
    public int QueuedScrapes { get; set; } = 200;
}
