using Crawlstone.Components.Words;
using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Features.Jobs.Views;

namespace Crawlstone.Features.Jobs.Pages;

// How far a job is, or how it ended, in sentences
internal static class ProgressWords
{
    public static string Of(JobDetails job) =>
        job.Status switch
        {
            JobStatus.Running => Running(job),
            JobStatus.Completed => $"Completed{After("in", job)}. {Fetched(job)}",
            JobStatus.Failed => $"Failed{After("after", job)}. {Reason(job)}",
            _ => $"Cancelled{(job.CancelledBy is { } by ? $" by {by}" : "")}{After("after", job)}. {Fetched(job)}"
        };

    private static string Running(JobDetails job)
    {
        var isCrawl = job.Kind is JobKind.Crawl;
        if (Done(job) == 0)
        {
            return isCrawl
                ? $"No pages done yet. {job.Total:N0} found so far.{SkippedOf(job)}"
                : $"No pages done yet. {job.Total:N0} to go.{SkippedOf(job)}";
        }

        var found = isCrawl ? " found so far" : "";
        var done = $"{Done(job):N0} of {job.Total:N0} pages{found} done{FailedOf(job)}.";
        var toGo = isCrawl
            ? $"{job.ToGo:N0} to go, and the crawl may find more."
            : $"{job.ToGo:N0} to go.";

        return $"{done} {toGo}{SkippedOf(job)}";
    }

    // What ended counts as the list does, and a cancel leaves pages that were never done
    private static string Fetched(JobDetails job) =>
        $"{Done(job):N0} of {Pages(job.Total)} done{FailedOf(job)}.{SkippedOf(job)}";

    // Done is every page that came to an end, a failed one too
    private static int Done(JobDetails job) => job.Completed + job.Failed;

    private static string Reason(JobDetails job) =>
        job.Error is { Length: > 0 } reason
            ? $"{BrowserErrorCodes.Without(reason).TrimEnd('.')}."
            : "No reason was recorded.";

    private static string FailedOf(JobDetails job) =>
        job.Failed > 0
            ? $", {job.Failed:N0} of them failed"
            : "";

    private static string SkippedOf(JobDetails job) =>
        job.Skipped > 0
            ? $" {job.Skipped:N0} skipped."
            : "";

    private static string Pages(int count) =>
        count == 1
            ? "1 page"
            : $"{count:N0} pages";

    private static string After(string preposition, JobDetails job) =>
        job.FinishedAt is { } end
            ? $" {preposition} {DurationWords.Of(end - job.StartedAt)}"
            : "";
}
