using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Options;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Politeness;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Fetch.Robots;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Fetch.Http;

// Fetches a page with a plain request, as a browser's navigation would ask for it
internal sealed class HttpRung(
    RedirectFollower redirects, RobotsPolicy robots, HostGate gate, IOptionsMonitor<FetchingOptions> options)
    : IFetchRung
{
    private const long Megabyte = 1024 * 1024;

    public async Task<FetchedPage> FetchAsync(
        FetchRequest request, Egress egress, CancellationToken cancellationToken)
    {
        var visit = CreateVisit(request, egress);
        var answer = await redirects.FollowAsync(visit, EnterAsync, cancellationToken);

        if (request.Purpose is FetchPurpose.Page)
            answer = await redirects.FollowRefreshAsync(visit, answer, EnterAsync, cancellationToken);

        return CreatePage(request, answer);

        async Task<IDisposable?> EnterAsync(Uri url, bool isNewOrigin, CancellationToken ct)
        {
            var delay = request.Needs.HostDelay ?? TimeSpan.Zero;

            if (request.Purpose is FetchPurpose.Page)
            {
                var verdict = await robots.CheckAsync(url, RobotsAccess.For(request, egress), ct);
                if (isNewOrigin) verdict.ThrowIfDenied();

                delay = verdict.CrawlDelay > delay ? verdict.CrawlDelay : delay;
            }

            return await gate.EnterAsync(url.IdnHost, delay, ct);
        }
    }

    private HttpVisit CreateVisit(FetchRequest request, Egress egress)
    {
        var limit = new BodyLimit(options.CurrentValue.MaxBodyMegabytes * Megabyte);

        return new HttpVisit(request.Url, egress, limit)
        {
            Headers = request.Headers,
            SkipTls = request.SkipTls,
            Purpose = request.Purpose,
            TakesFiles = request.TakesFiles,
            Traffic = request.Traffic,
            Languages = request.Languages
        };
    }

    private static FetchedPage CreatePage(FetchRequest request, HttpAnswer answer) =>
        new(
            RequestedUrl: request.Url,
            FinalUrl: answer.Url,
            StatusCode: answer.StatusCode,
            ContentType: answer.ContentType,
            Headers: answer.Headers,
            Body: answer.Body,
            DeclaredEncoding: answer.DeclaredEncoding,
            IsRendered: false,
            Screenshot: null,
            Actions: null
        );
}
