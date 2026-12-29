using System.Text.Json;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Firecrawl.Requests;
using Crawlstone.Engine.Firecrawl.Scrape;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Scrape.Formats;
using Crawlstone.Engine.Scrape.Requests;

namespace Crawlstone.Engine.Firecrawl.Parse;

// What Firecrawl's options mean for a file. Those of a fetch, such as headers or an age, have nothing to act on
internal static class CompatParseMapper
{
    private static readonly string[] Screenshots = ["screenshot", "screenshot@fullPage"];

    public static MappedOptions Map(CompatScrapeOptions sent)
    {
        RefuseBrowser(sent);
        var formats = NamedOption.ListOf("formats", sent.Formats);
        var parsers = NamedOption.ListOf("parsers", sent.Parsers);
        if (formats.FirstOrDefault(IsUnsupported) is { } unknown) throw Unsupported(unknown);

        var defaults = new RequestOptions();
        var request = new RequestOptions
        {
            TimeoutMs = sent.Timeout ?? defaults.TimeoutMs
        };

        var options = new ScrapeOptions
        {
            Formats = CompatFormats.Of(formats),
            Content = CompatOptionsMapper.ContentOf(sent),
            Request = request,
            Documents = CompatParsers.Of(sent.Parsers is null ? null : parsers)
        };

        var warnings = UnsupportedOptions
            .WarningsOf(sent.Others)
            .Concat(formats.Concat(parsers).SelectMany(option => option.Warnings))
            .Distinct()
            .ToList();

        return new MappedOptions(options, warnings);
    }

    // As Firecrawl's own clients do
    private static void RefuseBrowser(CompatScrapeOptions sent)
    {
        if (sent.Actions is { Count: > 0 }) throw NeedsPage("actions");
        if (Waits(sent.WaitFor)) throw NeedsPage("waitFor");
        if (sent.Location is not null) throw NeedsPage("location");
        if (sent.Mobile is true) throw NeedsPage("mobile");
        if (sent.Proxy is not (null or "basic" or "auto"))
            throw CompatRefusals.Of("proxy", "`proxy` must be `basic` or `auto` for a file.");
    }

    private static bool Waits(JsonElement? waitFor) =>
        CompatWaits.Apply(new BrowserOptions(), waitFor) is { WaitForMs: not 0 } or { WaitForSelector.Length: > 0 };

    private static CrawlstoneException NeedsPage(string field) =>
        CompatRefusals.Of(field, $"A file is not opened in a browser, so `{field}` is not supported.");

    private static bool IsUnsupported(NamedOption format) =>
        Screenshots.Contains(format.Name) || !FormatRequestConverter.Names.Contains(format.Name);

    private static CrawlstoneException Unsupported(NamedOption format)
    {
        var known = string.Join(", ", FormatRequestConverter.Names.Except(Screenshots));
        var name = CompatRefusals.Quote(format.Name);

        return CompatRefusals.Of(
            format.Path, $"Crawlstone does not support the format {name} for a file. It has {known}.");
    }
}
