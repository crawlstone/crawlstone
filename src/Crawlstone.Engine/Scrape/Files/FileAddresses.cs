using Crawlstone.Engine.Scrape.Results;
using Microsoft.AspNetCore.Http;

namespace Crawlstone.Engine.Scrape.Files;

// Puts the address a caller reached Crawlstone at in front of the files of a result
internal static class FileAddresses
{
    extension(HttpRequest request)
    {
        public BlobLink LinkOf(BlobLink file) =>
            file with
            {
                Url = $"{request.Scheme}://{request.Host}{request.PathBase}{file.Url}"
            };

        public ScrapeResult WithFiles(ScrapeResult result) =>
            result with
            {
                Screenshot = result.Screenshot is null ? null : request.LinkOf(result.Screenshot),
                Actions = result.Actions is null ? null : request.WithFiles(result.Actions)
            };

        private ActionOutputs WithFiles(ActionOutputs outputs) =>
            outputs with
            {
                Screenshots = [.. outputs.Screenshots.Select(request.LinkOf)],
                Pdfs = [.. outputs.Pdfs.Select(request.LinkOf)]
            };
    }
}
