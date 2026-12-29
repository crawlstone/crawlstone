using Crawlstone.Engine.Fetch.Ladder;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Scrape.Cache;
using Crawlstone.Engine.Scrape.Formats;
using Crawlstone.Engine.Scrape.Requests;
using Crawlstone.Engine.Tests.Scrape.Support;

namespace Crawlstone.Engine.Tests.Scrape.Cache;

public class PageQueryTests : UnitTestBase
{
    private static readonly DateTimeOffset Now = new(2026, 11, 2, 8, 0, 0, TimeSpan.Zero);

    private readonly PageCacheOptions _options = new();

    [Theory]
    [MemberData(nameof(ScrapeRequests.OfAnotherPage), MemberType = typeof(ScrapeRequests))]
    public void Given_An_Option_That_Changes_The_Page_The_Key_Is_Another(ScrapeRequest request)
    {
        // Act
        var query = QueryOf(request);

        // Assert
        query.CacheId.Should().NotBe(QueryOf(ScrapeRequests.Plain).CacheId);
    }

    [Theory]
    [MemberData(nameof(ScrapeRequests.OfTheSamePage), MemberType = typeof(ScrapeRequests))]
    public void Given_An_Option_That_Leaves_The_Page_Alone_The_Key_Is_The_Same(ScrapeRequest request)
    {
        // Act
        var query = QueryOf(request);

        // Assert
        query.CacheId.Should().Be(QueryOf(ScrapeRequests.Plain).CacheId);
    }

    [Theory]
    [MemberData(nameof(ScrapeRequests.FetchedAnotherWay), MemberType = typeof(ScrapeRequests))]
    public void Given_Another_Way_To_Fetch_Two_Requests_Do_Not_Share_One(ScrapeRequest request)
    {
        // Act
        var query = QueryOf(request);

        // Assert
        query.Should().NotBe(QueryOf(ScrapeRequests.Plain));
    }

    [Theory]
    [MemberData(nameof(ScrapeRequests.FetchedTheSameWay), MemberType = typeof(ScrapeRequests))]
    public void Given_What_Does_Not_Change_The_Fetch_Two_Requests_Share_One(ScrapeRequest request)
    {
        // Act
        var query = QueryOf(request);

        // Assert
        query.Should().Be(QueryOf(ScrapeRequests.Plain));
    }

    [Fact]
    public void Given_A_Window_Of_The_Screenshot_And_One_Of_The_Browser_The_Key_Has_The_One_That_Is_Used()
    {
        // Arrange
        var (small, large) = (new Viewport(800, 600), new Viewport(1_920, 1_080));
        var browser = ScrapeRequests.Plain with
        {
            Browser = new BrowserOptions
            {
                Viewport = small
            }
        };
        var both = browser with
        {
            Formats = [new ScreenshotFormat { Viewport = large }]
        };
        var screenshot = ScrapeRequests.Plain with
        {
            Formats = both.Formats
        };

        // Act
        var id = QueryOf(both).CacheId;

        // Assert
        id.Should().Be(QueryOf(screenshot).CacheId);
        id.Should().NotBe(QueryOf(browser).CacheId);
    }

    [Fact]
    public void Given_Two_Languages_Joined_Differently_The_Keys_Differ()
    {
        // Arrange
        var one = ScrapeRequests.Plain with
        {
            Request = new RequestOptions
            {
                Languages = ["de,en"]
            }
        };

        var two = ScrapeRequests.Plain with
        {
            Request = new RequestOptions
            {
                Languages = ["de", "en"]
            }
        };

        // Act
        var ids = new[] { QueryOf(one).CacheId, QueryOf(two).CacheId };

        // Assert
        ids.Should().OnlyHaveUniqueItems();
    }

    [Theory]
    [MemberData(nameof(ScrapeRequests.OfTheirCallerAlone), MemberType = typeof(ScrapeRequests))]
    public void Given_What_Only_Its_Caller_Has_A_Request_Shares_Nothing(ScrapeRequest request)
    {
        // Act
        var query = PageQuery.Of(request, _options);

        // Assert
        query.Should().BeNull();
    }

    [Theory]
    [InlineData(47, null, true)]
    [InlineData(48, null, true)]
    [InlineData(49, null, false)]
    [InlineData(2, 60 * 60 * 1_000L, false)]
    [InlineData(6 * 24, long.MaxValue, true)]
    [InlineData(8 * 24, long.MaxValue, false)]
    public void Given_A_Page_Of_Some_Age_It_Is_Taken_Up_To_The_Longest(int hours, long? maxAgeMs, bool isTaken)
    {
        // Arrange
        var query = QueryOf(WithCache(maxAgeMs, null));

        // Act
        var isSatisfied = query.IsSatisfiedBy(PageOfAge(hours), Now);

        // Assert
        isSatisfied.Should().Be(isTaken);
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(47, true)]
    [InlineData(49, false)]
    public void Given_A_Least_Age_Only_A_Page_Between_The_Two_Is_Taken(int hours, bool isTaken)
    {
        // Arrange
        var query = QueryOf(WithCache(null, 2 * 60 * 60 * 1_000));

        // Act
        var isSatisfied = query.IsSatisfiedBy(PageOfAge(hours), Now);

        // Assert
        isSatisfied.Should().Be(isTaken);
    }

    [Fact]
    public void Given_An_Entry_That_Has_Expired_It_Is_Not_Taken()
    {
        // Arrange
        var page = PageOfAge(1) with
        {
            ExpiresAt = Now
        };

        // Act
        var isSatisfied = QueryOf(ScrapeRequests.Plain).IsSatisfiedBy(page, Now);

        // Assert
        isSatisfied.Should().BeFalse();
    }

    [Theory]
    [InlineData(BrowserMode.Auto, FetchRung.Http, true)]
    [InlineData(BrowserMode.Always, FetchRung.Http, false)]
    [InlineData(BrowserMode.Never, FetchRung.Http, true)]
    [InlineData(BrowserMode.Auto, FetchRung.Browser, true)]
    [InlineData(BrowserMode.Always, FetchRung.Browser, true)]
    [InlineData(BrowserMode.Never, FetchRung.Browser, false)]
    public void Given_A_Browser_Mode_The_Page_Came_That_Way(BrowserMode mode, FetchRung rung, bool isTaken)
    {
        // Arrange
        var query = QueryOf(WithBrowser(new BrowserOptions
        {
            Mode = mode
        }));

        // Act
        var isSatisfied = query.IsSatisfiedBy(PageOfAge(1) with { Rung = rung }, Now);

        // Assert
        isSatisfied.Should().Be(isTaken);
    }

    [Theory]
    [InlineData(FetchRung.Http, 5_000, "#a", false)]
    [InlineData(FetchRung.Browser, 1_000, "#a", false)]
    [InlineData(FetchRung.Browser, 5_000, "#b", false)]
    [InlineData(FetchRung.Browser, 5_000, null, false)]
    [InlineData(FetchRung.Browser, 2_000, "#a", true)]
    public void Given_A_Wait_The_Browser_Waited_As_Long_For_The_Same(
        FetchRung rung, long waitedMs, string? selector, bool isTaken)
    {
        // Arrange
        var options = new BrowserOptions
        {
            WaitForMs = 2_000,
            WaitForSelector = "#a"
        };

        var page = PageOfAge(1) with
        {
            Rung = rung,
            WaitedMs = waitedMs,
            WaitedForSelector = selector
        };

        // Act
        var isSatisfied = QueryOf(WithBrowser(options)).IsSatisfiedBy(page, Now);

        // Assert
        isSatisfied.Should().Be(isTaken);
    }

    [Theory]
    [InlineData(ProxyUse.Auto, FetchRung.ProxyHttp, true)]
    [InlineData(ProxyUse.Never, FetchRung.ProxyHttp, false)]
    [InlineData(ProxyUse.Never, FetchRung.Http, true)]
    [InlineData(ProxyUse.Always, FetchRung.Http, false)]
    [InlineData(ProxyUse.Always, FetchRung.ProxyHttp, true)]
    public void Given_A_Proxy_Choice_The_Page_Came_That_Way(ProxyUse proxy, FetchRung rung, bool isTaken)
    {
        // Arrange
        var request = ScrapeRequests.Plain with
        {
            Request = new RequestOptions
            {
                Proxy = proxy
            }
        };

        // Act
        var isSatisfied = QueryOf(request).IsSatisfiedBy(PageOfAge(1) with { Rung = rung }, Now);

        // Assert
        isSatisfied.Should().Be(isTaken);
    }

    [Fact]
    public void Given_A_Screenshot_Or_No_Age_Nothing_Is_Read()
    {
        // Arrange
        var screenshot = ScrapeRequests.Plain with
        {
            Formats = [new ScreenshotFormat()]
        };

        // Act
        var queries = new[] { QueryOf(screenshot), QueryOf(WithCache(0, null)) };

        // Assert
        queries.Should().OnlyContain(query => !query.ReadsCache);
    }

    [Fact]
    public void Given_A_Cache_That_Is_Off_Nothing_Is_Read_Or_Stored()
    {
        // Arrange
        _options.Enabled = false;

        // Act
        var query = QueryOf(ScrapeRequests.Plain);

        // Assert
        query.ReadsCache.Should().BeFalse();
        _options.Stores(ScrapeRequests.Plain).Should().BeFalse();
    }

    [Fact]
    public void Given_A_Picture_In_A_Window_Of_Its_Own_The_Page_Is_Kept_For_Nobody_Else()
    {
        // Arrange
        var usual = ScrapeRequests.Plain with
        {
            Formats = [new ScreenshotFormat()]
        };
        var narrow = ScrapeRequests.Plain with
        {
            Formats = [new ScreenshotFormat { Viewport = new Viewport(400, 800) }]
        };

        // Act & Assert
        _options.Stores(usual).Should().BeTrue();
        _options.Stores(narrow).Should().BeFalse();
    }

    private PageQuery QueryOf(ScrapeRequest request) => PageQuery.Of(request, _options)!;

    private static ScrapeRequest WithBrowser(BrowserOptions options) =>
        ScrapeRequests.Plain with
        {
            Browser = options
        };

    private static ScrapeRequest WithCache(long? maxAgeMs, long? minAgeMs) =>
        ScrapeRequests.Plain with
        {
            Cache = new CacheOptions
            {
                MaxAgeMs = maxAgeMs,
                MinAgeMs = minAgeMs
            }
        };

    private static CachedPage PageOfAge(int hours) =>
        new()
        {
            Id = "0",
            Url = ScrapeRequests.Plain.Url,
            FinalUrl = ScrapeRequests.Plain.Url,
            StatusCode = 200,
            Rung = FetchRung.Http,
            IsRendered = false,
            BlocksAds = new BrowserOptions().BlockAds,
            FetchedAt = Now.AddHours(-hours),
            ExpiresAt = Now.AddDays(30),
            BodyBlob = "blob"
        };
}
