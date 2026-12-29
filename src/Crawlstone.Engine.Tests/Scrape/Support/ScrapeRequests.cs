using Crawlstone.Engine.Content.Options;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Scrape.Cache;
using Crawlstone.Engine.Scrape.Formats;
using Crawlstone.Engine.Scrape.Requests;

namespace Crawlstone.Engine.Tests.Scrape.Support;

// Requests that differ from the plain one in a single option
public static class ScrapeRequests
{
    public static ScrapeRequest Plain { get; } = new()
    {
        Url = new Uri("https://shop.example/a?b=c")
    };

    public static TheoryData<ScrapeRequest> OfAnotherPage =>
    [
        Plain with { Url = new Uri("https://shop.example/a?b=d") },
        Plain with { Url = new Uri("http://shop.example/a?b=c") },
        Plain with { Browser = new BrowserOptions { Mobile = true } },
        Plain with { Browser = new BrowserOptions { Viewport = new Viewport(800, 600) } },
        Plain with { Browser = new BrowserOptions { ColorScheme = PageColors.Dark } },
        Plain with { Browser = new BrowserOptions { IncludeFrames = false } },
        Plain with { Formats = [new ScreenshotFormat { Viewport = new Viewport(800, 600) }] },
        Plain with { Request = new RequestOptions { Country = "at" } },
        Plain with { Request = new RequestOptions { Languages = ["de"] } }
    ];

    public static TheoryData<ScrapeRequest> OfTheSamePage =>
    [
        Plain with { Url = new Uri("https://SHOP.example:443/a?b=c") },
        Plain with { Formats = [new HtmlFormat(), new LinksFormat()] },
        Plain with { Content = new ContentOptions { Exclude = [".ad"] } },
        Plain with { Cache = new CacheOptions { MaxAgeMs = 1 } },
        Plain with { Request = new RequestOptions { TimeoutMs = 5_000 } }
    ];

    public static TheoryData<ScrapeRequest> FetchedAnotherWay =>
    [
        Plain with { Browser = new BrowserOptions { Mode = BrowserMode.Always } },
        Plain with { Browser = new BrowserOptions { WaitForMs = 100 } },
        Plain with { Browser = new BrowserOptions { WaitForSelector = "#a" } },
        Plain with { Browser = new BrowserOptions { BlockAds = !new BrowserOptions().BlockAds } },
        Plain with { Request = new RequestOptions { Proxy = ProxyUse.Never } },
        Plain with { Cache = new CacheOptions { MaxAgeMs = 0 } },
        Plain with { Cache = new CacheOptions { MinAgeMs = 1 } },
        Plain with { Formats = [new ScreenshotFormat()] }
    ];

    public static TheoryData<ScrapeRequest> FetchedTheSameWay =>
    [
        Plain with { Request = new RequestOptions { TimeoutMs = 5_000 } },
        Plain with { Cache = new CacheOptions { Store = false } },
        Plain with { Formats = [new HtmlFormat()] },
        Plain with { Url = new Uri("https://shop.example/a?utm_source=x&b=c&mc_eid=1") }
    ];

    public static TheoryData<ScrapeRequest> OfTheirCallerAlone =>
    [
        Plain with { Request = new RequestOptions { Headers = Header("Cookie") } },
        Plain with { Request = new RequestOptions { Headers = Header("Authorization") } },
        Plain with { Request = new RequestOptions { Headers = Header("X-Anything") } },
        Plain with { Request = new RequestOptions { SkipTlsVerification = true } },
        Plain with { Browser = new BrowserOptions { Actions = [new PressAction { Key = "Enter" }] } }
    ];

    private static Dictionary<string, string> Header(string name) =>
        new()
        {
            [name] = "value"
        };
}
