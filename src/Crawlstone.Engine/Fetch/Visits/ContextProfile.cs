using System.Text.RegularExpressions;
using Crawlstone.Engine.Fetch.Http;
using Crawlstone.Engine.Fetch.Requests;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Fetch.Visits;

// Who the browser says it is, and how large its window is
internal sealed partial class ContextProfile(RequestHeaders headers)
{
    private static readonly ViewportSize Desktop = new()
    {
        Width = 1366,
        Height = 768
    };

    private static readonly ViewportSize Phone = new()
    {
        Width = 412,
        Height = 915
    };

    // Twice as sharp, a wider window would take more memory than any other picture
    private const int WidestOfPhones = 3_840;

    public BrowserNewContextOptions Create(FetchRequest request)
    {
        var needs = request.Needs;
        var languages = LanguagesOf(request);

        // The caller's other headers are for one site, and these go to every one a page asks
        var forEveryone = new Dictionary<string, string>
        {
            ["Accept-Language"] = languages
        };

        return new BrowserNewContextOptions
        {
            UserAgent = headers.UserAgentOf(request.Headers) ?? ChromeIdentity.UserAgentOf(needs.Mobile),
            Locale = LocaleOf(languages),
            TimezoneId = CountryTimezones.Of(request.Country),
            ExtraHTTPHeaders = forEveryone,
            ViewportSize = ViewportOf(needs),
            ScreenSize = ScreenOf(needs),
            ColorScheme = needs.ColorScheme is PageColors.Dark ? ColorScheme.Dark : ColorScheme.Light,
            IsMobile = needs.Mobile,
            HasTouch = needs.Mobile,
            DeviceScaleFactor = needs.Mobile && ViewportOf(needs).Width <= WidestOfPhones ? 2 : 1,
            IgnoreHTTPSErrors = request.SkipTls,
            ServiceWorkers = ServiceWorkerPolicy.Block,
            AcceptDownloads = false
        };
    }

    public string LanguagesOf(FetchRequest request) => headers.LanguagesOf(request.Headers, request.Languages);

    private static ViewportSize ViewportOf(FetchNeeds needs)
    {
        if ((needs.Screenshot?.Viewport ?? needs.Viewport) is not { } chosen) return needs.Mobile ? Phone : Desktop;

        return new ViewportSize
        {
            Width = chosen.Width,
            Height = chosen.Height
        };
    }

    private static ScreenSize ScreenOf(FetchNeeds needs)
    {
        var viewport = ViewportOf(needs);

        return new ScreenSize
        {
            Width = viewport.Width,
            Height = viewport.Height
        };
    }

    // Chrome opens no page for a locale it can't read
    private static string? LocaleOf(string languages)
    {
        var first = languages.Split(',', ';')[0].Trim();

        return LanguageTag().IsMatch(first)
            ? first
            : null;
    }

    [GeneratedRegex("^[A-Za-z]{2,3}(-[A-Za-z]{4})?(-([A-Za-z]{2}|[0-9]{3}))?$")]
    private static partial Regex LanguageTag();
}
