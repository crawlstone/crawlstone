using System.Globalization;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Search.Options;
using Crawlstone.Engine.Search.Requests;
using Crawlstone.Dashboard.Playground.Drafts;
using Crawlstone.Dashboard.Playground.Runs;
using Crawlstone.Ui.Foundations.Icons;

namespace Crawlstone.Dashboard.Playground.Formats;

// How the playground words what it offers, does and got
internal static class PlaygroundWords
{
    public static string Of(ResultFormat format) =>
        format switch
        {
            ResultFormat.Html => "HTML",
            ResultFormat.RawHtml => "Raw HTML",
            ResultFormat.Json => "JSON",
            _ => format.ToString()
        };

    public static IconName IconOf(ResultFormat format) =>
        format switch
        {
            ResultFormat.Html => IconName.Code,
            ResultFormat.RawHtml => IconName.FileCode,
            ResultFormat.Links => IconName.Link,
            ResultFormat.Images => IconName.LayoutDashboard,
            ResultFormat.Screenshot => IconName.Monitor,
            ResultFormat.Json => IconName.List,
            ResultFormat.Summary => IconName.ScrollText,
            _ => IconName.FileText
        };

    public static IconName IconOf(SearchSource source) =>
        source switch
        {
            SearchSource.News => IconName.ScrollText,
            SearchSource.Images => IconName.LayoutDashboard,
            _ => IconName.Globe
        };

    public static string OptionsSet(int count) =>
        count == 0
            ? "Options"
            : $"Options, {count} set";

    public static string Of(BrowserMode mode) =>
        mode switch
        {
            BrowserMode.Always => "Always",
            BrowserMode.Never => "Never",
            _ => "When needed"
        };

    public static string Of(ProxyUse use) =>
        use switch
        {
            ProxyUse.Always => "Always",
            ProxyUse.Never => "Never",
            _ => "When blocked"
        };

    public static string Of(ActionKind kind) =>
        kind switch
        {
            ActionKind.WaitFor => "Wait for an element",
            ActionKind.Type => "Type text",
            ActionKind.Press => "Press a key",
            ActionKind.Screenshot => "Take a screenshot",
            ActionKind.Script => "Run a script",
            ActionKind.Pdf => "Save as PDF",
            ActionKind.Scrape => "Keep the HTML",
            _ => kind.ToString()
        };

    public static string Of(SearchProviderKind provider) =>
        provider is SearchProviderKind.SearXng
            ? "SearXNG"
            : provider.ToString();

    public static string OfRange(string range) =>
        range switch
        {
            "" => "Any time",
            nameof(TimeRangePreset.Day) => "Past day",
            nameof(TimeRangePreset.Week) => "Past week",
            nameof(TimeRangePreset.Month) => "Past month",
            nameof(TimeRangePreset.Year) => "Past year",
            _ => "Custom dates"
        };

    public static string Doing(RunStep? step) =>
        step switch
        {
            RunStep.Http => "Fetching directly",
            RunStep.Browser => "Rendering in the browser",
            RunStep.ProxyHttp => "Fetching through a proxy",
            RunStep.ProxyBrowser => "Rendering in the browser through a proxy",
            RunStep.Model => "The language model reads the page",
            _ => "Getting the page"
        };

    public static string SizeOf(int characters) =>
        characters switch
        {
            < 1_000 => string.Create(CultureInfo.CurrentCulture, $"{characters} characters"),
            < 1_000_000 => string.Create(CultureInfo.CurrentCulture, $"{characters / 1_000.0:0} KB"),
            _ => string.Create(CultureInfo.CurrentCulture, $"{characters / 1_000_000.0:0.0} MB")
        };

    // A message of the API in the page's words, with the full stop some come without
    public static string Sentence(string? message)
    {
        if (string.IsNullOrEmpty(message)) return "";

        var text = StepWords.Of(message);

        return text[^1] is '.' or '!' or '?'
            ? text
            : $"{text}.";
    }

    // A failure's message without what the heading above it says already
    public static string MessageOf(CrawlstoneError error) =>
        error.Code is ErrorCode.SearchUnavailable
            ? WithoutOpening(error.Message, "Search is unavailable. ")
            : error.Message;

    private static string WithoutOpening(string message, string opening)
    {
        var rest = message.StartsWith(opening, StringComparison.Ordinal) ? message[opening.Length..] : message;

        return string.IsNullOrWhiteSpace(rest)
            ? message
            : rest;
    }

    // What to do about a failure, or null where its message says all there is
    public static string? AdviceOn(ErrorCode code, bool isOwnServer) =>
        code switch
        {
            ErrorCode.RobotsDenied when !isOwnServer => "Choose another page.",
            ErrorCode.TooLarge when !isOwnServer => "Choose a smaller page.",
            ErrorCode.PaymentRequired when !isOwnServer => null,
            ErrorCode.Internal when !isOwnServer => "Try again in a moment.",
            ErrorCode.BlockedAddress => "Crawlstone only visits public web addresses.",
            ErrorCode.RobotsDenied =>
                "Choose another page, or change how Crawlstone treats robots.txt in its configuration.",
            ErrorCode.NotCached => "Turn on “Skip the cache” to fetch the page.",
            ErrorCode.Timeout => "Raise the timeout under “Options”, or wait for less.",
            ErrorCode.TooLarge => "Raise the page size in the configuration, or choose a smaller page.",
            ErrorCode.PaymentRequired => "Try again once the payment is settled.",
            ErrorCode.RateLimited => "Try again in a moment.",
            ErrorCode.DnsFailed => "Check the address for typing errors.",
            ErrorCode.ConnectionFailed => "The site may be down. Try again later, or through a proxy.",
            ErrorCode.TlsFailed => "If you trust the site, turn on “Accept any certificate” under “Options”.",
            ErrorCode.Internal => "Try again. If it stays, the log of the server tells more.",
            _ => null
        };
}
