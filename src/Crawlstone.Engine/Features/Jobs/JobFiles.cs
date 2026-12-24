using Crawlstone.Engine.Features.Scraping;

namespace Crawlstone.Engine.Features.Jobs;

/// <summary>The screenshots and PDFs of a job's page, which live as long as its result.</summary>
internal static class JobFiles
{
    extension(ScrapeResult result)
    {
        public IReadOnlyList<string> FileTokens =>
        [
            .. result.Files.Select(file => file.Url[(file.Url.LastIndexOf('/') + 1)..])
        ];

        private IEnumerable<BlobLink> Files =>
        [
            .. result.Screenshot is null ? [] : new[] { result.Screenshot },
            .. result.Actions?.Screenshots ?? [],
            .. result.Actions?.Pdfs ?? []
        ];

        /// <summary>The result with the time its files go, which the scrape couldn't know.</summary>
        public ScrapeResult WithFilesUntil(DateTimeOffset expiresAt) =>
            result with
            {
                Screenshot = result.Screenshot?.Until(expiresAt),
                Actions = result.Actions?.Until(expiresAt)
            };
    }

    extension(ActionOutputs outputs)
    {
        private ActionOutputs Until(DateTimeOffset expiresAt) =>
            outputs with
            {
                Screenshots = [.. outputs.Screenshots.Select(file => file.Until(expiresAt))],
                Pdfs = [.. outputs.Pdfs.Select(file => file.Until(expiresAt))]
            };
    }

    extension(BlobLink file)
    {
        private BlobLink Until(DateTimeOffset expiresAt) =>
            file with
            {
                ExpiresAt = expiresAt
            };
    }
}
