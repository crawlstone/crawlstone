using System.Text.Json;

namespace Crawlstone.Engine.Firecrawl.Jobs;

// What a language model made of a prompt, and the request with it wherever the caller said nothing
internal sealed record CrawlPlan(IReadOnlyDictionary<string, JsonElement> Generated, CompatCrawlRequest Request);
