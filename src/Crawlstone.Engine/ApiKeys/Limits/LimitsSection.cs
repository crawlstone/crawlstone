using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.ApiKeys.Limits;

/// <summary>
/// <see cref="LimitsOptions"/> as the dashboard edits them.
/// </summary>
public static class LimitsSection
{
    public static EditableSection Editable { get; } = new(
        LimitsOptions.Section,
        "Limits",
        [
            new(
                Name: nameof(LimitsOptions.RequestsPerMinute),
                Label: "Requests",
                Help: "How many requests a key without a limit of its own may send.")
            {
                Unit = "per minute"
            },
            new(
                Name: nameof(LimitsOptions.StatusRequestsPerMinute),
                Label: "Status requests",
                Help: "How often a key may ask how a job is doing, on top.")
            {
                Unit = "per minute"
            },
            new(
                Name: nameof(LimitsOptions.ConcurrentScrapes),
                Label: "Scrapes at once",
                Help: "How many scrapes callers wait for run at the same time."),
            new(
                Name: nameof(LimitsOptions.QueuedScrapes),
                Label: "Waiting scrapes",
                Help: "How many more wait for their turn before Crawlstone refuses one.")
        ])
    {
        Description = "How much callers may ask for before Crawlstone turns them away."
    };
}
