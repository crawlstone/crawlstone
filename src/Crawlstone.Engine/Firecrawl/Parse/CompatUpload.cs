using Crawlstone.Engine.Firecrawl.Scrape;
using Crawlstone.Engine.Scrape.Requests;

namespace Crawlstone.Engine.Firecrawl.Parse;

// The form of a parse: the file, and the options that came with it
internal sealed record CompatUpload(UploadedFile File, CompatScrapeOptions Options);
