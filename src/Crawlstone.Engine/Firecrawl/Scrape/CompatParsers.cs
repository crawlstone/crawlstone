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

        return sent.LastOrDefault(parser => parser.Name is Pdf) is { } pdf
            ? OptionsOf(pdf)
            : new DocumentOptions
            {
                Parse = false,
                ReturnUnread = true
            };
    }

    private static DocumentOptions OptionsOf(NamedOption pdf) =>
        pdf.Json.ValueKind is JsonValueKind.Object
            ? CompatJson.Read<CompatPdfParser>(pdf.Json, pdf.Path).Options
            : new DocumentOptions();

    private static Exception Unsupported(NamedOption parser)
    {
        var name = CompatRefusals.Quote(parser.Name);

        return CompatRefusals.Of(parser.Path, $"Crawlstone does not support the parser {name}. It has `{Pdf}`.");
    }
}
