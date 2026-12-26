namespace Crawlstone.Engine.Features.Settings;

/// <summary>
/// How long Crawlstone keeps disposable data.
/// </summary>
public sealed class RetentionOptions
{
    // Lives here since every feature that stores something disposable reads it and all may name this one
    public const string Section = "Crawlstone:Retention";

    /// <summary>
    /// How many days the request log keeps a request.
    /// </summary>
    public int RequestLogDays { get; set; } = 30;

    /// <summary>
    /// How many hours the link to a screenshot or PDF works.
    /// </summary>
    public int FileHours { get; set; } = 24;

    /// <summary>
    /// How many days the audit log keeps an entry, <c>0</c> to keep it forever.
    /// </summary>
    public int AuditDays { get; set; }
}
