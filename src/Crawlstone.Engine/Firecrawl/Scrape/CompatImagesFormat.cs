using System.Text.Json;
using Crawlstone.Engine.Scrape.Formats;

namespace Crawlstone.Engine.Firecrawl.Scrape;

// Firecrawl's options of the format `images`; what `enrich` and `dedupe` would add has a warning
internal sealed record CompatImagesFormat
{
    public bool? Detailed { get; init; }

    public JsonElement? Enrich { get; init; }

    public JsonElement? Dedupe { get; init; }

    // Both of the others ask for details too
    public ImagesFormat Format =>
        new()
        {
            IncludeAlt = IsEnriched || (Detailed ?? IsDeduped)
        };

    private bool IsEnriched => Enrich is { ValueKind: JsonValueKind.Array } parts && parts.GetArrayLength() > 0;

    private bool IsDeduped => Dedupe is { ValueKind: JsonValueKind.String } mode && mode.ValueEquals("visual");
}
