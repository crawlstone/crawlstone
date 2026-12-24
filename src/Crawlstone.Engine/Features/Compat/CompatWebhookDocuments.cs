using Crawlstone.Engine.Features.Compat.Responses;
using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Engine.Features.Jobs.Webhooks;
using Crawlstone.Engine.Features.Scraping;

namespace Crawlstone.Engine.Features.Compat;

/// <summary>The pages in the webhooks of a compat job, as its status shows them.</summary>
internal sealed class CompatWebhookDocuments(PublicAddress address) : IWebhookDocuments
{
    private const string NoAddress =
        "Links to files are paths at Crawlstone's own address, since `Crawlstone:PublicUrl` is not set.";

    public object Of(JobPageResult page, ScrapeResult? result)
    {
        var source = page.Url.OriginalString;
        if (result is null) return CompatDocuments.WithoutResult(source);

        var documents = new CompatDocuments(address.WithoutRequest ?? "");

        return documents.Of(result, source, WarningsOf(result));
    }

    private string[] WarningsOf(ScrapeResult result)
    {
        var hasFiles = result.Screenshot is not null
            || result.Actions is { Screenshots.Count: > 0 } or { Pdfs.Count: > 0 };

        return hasFiles && address.WithoutRequest is null
            ? [NoAddress]
            : [];
    }
}
