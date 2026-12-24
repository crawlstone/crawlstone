using System.ComponentModel.DataAnnotations;
using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Settings;

// Here, since every feature that stores something disposable reads it and all of them may name this one
[RuntimeSettings("Retention", Order = 110)]
public sealed class RetentionOptions
{
    [Setting("Request log", "How long the request log keeps a request.", Unit = "days"), Range(1, 3650)]
    public int RequestLogDays { get; set; } = 30;

    [Setting("Files", "How long the link to a screenshot or PDF works.", Unit = "hours"), Range(1, 8760)]
    public int FileHours { get; set; } = 24;

    [Setting("Audit log", "How long the audit log keeps an entry. 0 keeps it forever.", Unit = "days")]
    [Range(0, 36_500)]
    public int AuditDays { get; set; }
}
