using Crawlstone.Engine.Extraction;

namespace Crawlstone.Engine.Scraping;

// What is left of a page once it is read: what the caller gets, and what a language model reads
internal sealed record PageReading(ScrapeResult Result, PageText Text);
