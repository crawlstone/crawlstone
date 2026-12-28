using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Jobs.Options;

/// <summary>
/// <see cref="JobsOptions"/> as the dashboard edits them.
/// </summary>
public static class JobsSection
{
    public static EditableSection Editable { get; } = new(
        JobsOptions.Section,
        "Jobs",
        [
            new(
                Name: nameof(JobsOptions.Workers),
                Label: "Pages at once",
                Help: "How many pages of all jobs together are scraped at the same time."),
            new(
                Name: nameof(JobsOptions.DefaultConcurrency),
                Label: "Pages per job",
                Help: "How many pages of one job are under way at once when its request doesn't say."),
            new(
                Name: nameof(JobsOptions.MaxConcurrency),
                Label: "Most pages per job",
                Help: "What a request may ask for. More counts as this many."),
            new(
                Name: nameof(JobsOptions.MaxPagesPerCrawl),
                Label: "Pages of a crawl",
                Help: "The most pages a crawl may have. A request for more gets this many.")
            {
                Unit = "pages"
            },
            new(
                Name: nameof(JobsOptions.RetentionHours),
                Label: "Results",
                Help: "How long the pages of a job are kept after its end.")
            {
                Unit = "hours"
            }
        ])
    {
        Description = "How much crawls and batches do at once, and how long their pages stay."
    };
}
