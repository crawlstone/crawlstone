using Flint.Features.Compat.Responses;
using Flint.Features.Jobs;
using Flint.Features.Jobs.Webhooks;
using Flint.Features.Scraping;

namespace Flint.Features.Compat;

/// <summary>The pages in the webhooks of a compat job, as its status shows them.</summary>
internal sealed class CompatWebhookDocuments(PublicAddress address) : IWebhookDocuments
{
    private const string NoAddress =
        "Links to files are paths at Flint's own address, since `Flint:PublicUrl` is not set.";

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
