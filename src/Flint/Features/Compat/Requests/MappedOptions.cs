using Flint.Features.Scraping;

namespace Flint.Features.Compat.Requests;

/// <summary>Firecrawl's options as Flint's own, and what was lost on the way.</summary>
internal sealed record MappedOptions(ScrapeOptions Options, IReadOnlyList<string> Warnings);
