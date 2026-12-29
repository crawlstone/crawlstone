using System.Text.Json;
using Crawlstone.Engine.Content.Options;
using Crawlstone.Engine.Firecrawl.Requests;

namespace Crawlstone.Engine.Firecrawl.Scrape;

internal static class CompatParsers
{
    private const string Pdf = "pdf";

    private const string Image = "image";

    // A list replaces the default, so an empty one turns parsing off
    public static DocumentOptions Of(IReadOnlyList<NamedOption>? sent)
    {
        if (sent is null) return new DocumentOptions();
        if (sent.FirstOrDefault(parser => parser.Name is not (Pdf or Image)) is { } unknown) throw Unsupported(unknown);

        var pdf = sent.LastOrDefault(parser => parser.Name is Pdf);
        return new DocumentOptions
        {
            Parse = pdf is not null,
            ReturnUnread = pdf is null,
            MaxPages = pdf is null ? null : MaxPagesOf(pdf)
        };
    }

    private static int? MaxPagesOf(NamedOption pdf) =>
        pdf.Json.ValueKind is JsonValueKind.Object
            ? CompatJson.Read<DocumentOptions>(pdf.Json, pdf.Path).MaxPages
            : null;

    private static Exception Unsupported(NamedOption parser)
    {
        var name = CompatRefusals.Quote(parser.Name);

        return CompatRefusals.Of(parser.Path, $"Crawlstone does not support the parser {name}. It has `{Pdf}`.");
    }
}
