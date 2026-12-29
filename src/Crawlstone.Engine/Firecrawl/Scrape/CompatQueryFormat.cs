using Crawlstone.Engine.Scrape.Formats;

namespace Crawlstone.Engine.Firecrawl.Scrape;

// Firecrawl's old format `query`, which became `question` and `highlights`
internal sealed record CompatQueryFormat
{
    public const string Name = "query";

    public string? Prompt { get; init; }

    public string? Mode { get; init; }

    // Null for a mode that never was
    public FormatRequest? Format =>
        Mode switch
        {
            null or "freeform" => new QuestionFormat { Question = Prompt ?? "" },
            "directQuote" => new HighlightsFormat { Query = Prompt ?? "" },
            _ => null
        };
}
