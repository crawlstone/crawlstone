using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Ui.Primitives;

namespace Crawlstone.Features.Jobs.Pages;

// What the list and the page of a job say alike
internal static class JobWords
{
    public static Tone ToneOf(JobStatus status) =>
        status switch
        {
            JobStatus.Running => Tone.Info,
            JobStatus.Completed => Tone.Success,
            JobStatus.Failed => Tone.Danger,
            _ => Tone.Neutral
        };

    /// <summary>What a job is about: where a crawl starts, or the site of a batch's first page.</summary>
    public static string NameOf(JobKind kind, Uri? url, string? host) =>
        (kind, url) switch
        {
            (JobKind.Crawl, { AbsolutePath: "/", Query: "" }) => url.IdnHost,
            (JobKind.Crawl, not null) => $"{url.IdnHost}{url.PathAndQuery}",
            _ => host ?? "No address"
        };
}
