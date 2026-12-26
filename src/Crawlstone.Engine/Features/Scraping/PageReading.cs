using Crawlstone.Engine.Features.Extraction;

namespace Crawlstone.Engine.Features.Scraping;

// What is left of a page once it is read: what the caller gets, and what a language model reads
internal sealed record PageReading(ScrapeResult Result, PageText Text);
