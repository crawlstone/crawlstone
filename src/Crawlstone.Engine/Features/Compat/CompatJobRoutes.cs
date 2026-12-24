using Crawlstone.Engine.Features.Jobs;

namespace Crawlstone.Engine.Features.Compat;

/// <summary>Where the jobs of a kind are found.</summary>
internal static class CompatJobRoutes
{
    public const string Crawls = "/v2/crawl";

    public const string Batches = "/v2/batch/scrape";

    public static string UrlOf(JobKind kind, Guid id) =>
        kind is JobKind.Crawl
            ? $"{Crawls}/{id}"
            : $"{Batches}/{id}";
}
