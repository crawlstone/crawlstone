namespace Crawlstone.Engine.Features.Settings;

// Here, since every feature that stores something disposable reads it and all of them may name this one
public sealed class RetentionOptions
{
    public const string Section = "Crawlstone:Retention";

    // How long the request log keeps a request, in days
    public int RequestLogDays { get; set; } = 30;

    // How long the link to a screenshot or PDF works, in hours
    public int FileHours { get; set; } = 24;

    // How long the audit log keeps an entry, in days; 0 keeps it forever
    public int AuditDays { get; set; }
}
