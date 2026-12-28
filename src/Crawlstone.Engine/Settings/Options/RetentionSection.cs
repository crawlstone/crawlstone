using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Settings.Options;

/// <summary>
/// <see cref="RetentionOptions"/> as the dashboard edits them.
/// </summary>
public static class RetentionSection
{
    public static EditableSection Editable { get; } = new(
        RetentionOptions.Section,
        "Retention",
        [
            new(
                Name: nameof(RetentionOptions.RequestLogDays),
                Label: "Request log",
                Help: "How long the request log keeps a request.")
            {
                Unit = "days"
            },
            new(
                Name: nameof(RetentionOptions.FileHours),
                Label: "Files",
                Help: "How long the link to a screenshot or PDF works.")
            {
                Unit = "hours"
            },
            new(
                Name: nameof(RetentionOptions.AuditDays),
                Label: "Audit log",
                Help: "How long the audit log keeps an entry. 0 keeps it forever.")
            {
                Unit = "days"
            }
        ])
    {
        Description = "How long Crawlstone keeps what it only needs for a while.",
        Note = "A shorter time deletes what is older within the hour, for good."
    };
}
