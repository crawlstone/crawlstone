using System.Text;
using Crawlstone.Engine.Fetch.Http;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;

namespace Crawlstone.Engine.Tests.Fetch.Http;

public class HttpRungTests(FetchingFixture fixture) : FetchingTestBase(fixture)
{
    private const int Megabyte = 1024 * 1024;

    [Theory]
    [InlineData(301)]
    [InlineData(302)]
    [InlineData(303)]
    [InlineData(307)]
    [InlineData(308)]
    public async Task Given_A_Redirect_It_Is_Followed_With_A_Get(int status)
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/old", SiteAnswers.Redirect("/new?from=old", status))
            .Answer("/new", SiteAnswers.Html(Pages.Page));

        // Act
        var outcome = await Fetcher.FetchAsync(PageAt(host.Url("/old")), Ct);

        // Assert
        outcome.Page.RequestedUrl.Should().Be(host.Url("/old"));
        outcome.Page.FinalUrl.Should().Be(host.Url("/new?from=old"));
        host.Paths.Should().Equal("/robots.txt", "/old", "/new?from=old");
    }

    [Fact]
    public async Task Given_A_Redirect_To_A_Path_With_Umlauts_It_Is_Followed()
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Redirect("/über-uns"))
            .Answer("/über-uns", SiteAnswers.Html(Pages.Page));

        // Act
        var outcome = await Fetcher.FetchAsync(PageAt(host.Url("/")), Ct);

        // Assert
        outcome.Page.FinalUrl.Should().Be(host.Url("/%C3%BCber-uns"));
    }

    [Fact]
    public async Task Given_The_Same_Location_Twice_It_Is_Followed()
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/", Twice("Location", "/next", "/next", 302))
            .Answer("/next", SiteAnswers.Html(Pages.Page));

        // Act
        var outcome = await Fetcher.FetchAsync(PageAt(host.Url("/")), Ct);

        // Assert
        outcome.Page.FinalUrl.Should().Be(host.Url("/next"));
    }

    [Fact]
    public async Task Given_Two_Content_Types_The_Last_One_Counts()
    {
        // Arrange
        const string last = "text/html; charset=windows-1252";
        var host = Site.NewHost().Answer("/", Twice("Content-Type", "text/html", last, 200));

        // Act
        var outcome = await Fetcher.FetchAsync(PlainPageAt(host.Url("/")), Ct);

        // Assert
        outcome.Page.ContentType.Should().Be(last);
        outcome.Page.DeclaredEncoding?.WebName.Should().Be("windows-1252");
    }

    [Fact]
    public async Task Given_Ten_Redirects_The_Page_Behind_Them_Comes_Back()
    {
        // Arrange
        var host = ChainOf(10);

        // Act
        var outcome = await Fetcher.FetchAsync(PageAt(host.Url("/0")), Ct);

        // Assert
        outcome.Page.FinalUrl.Should().Be(host.Url("/10"));
    }

    [Fact]
    public async Task Given_Eleven_Redirects_The_Chain_Is_Given_Up()
    {
        // Arrange
        var host = ChainOf(11);

        // Act
        var error = await Fetching(PageAt(host.Url("/0"))).Assert.FailsWithAsync(ErrorCode.ConnectionFailed);

        // Assert
        error.Message.Should().Be("The site redirects more than 10 times");
    }

    [Fact]
    public async Task Given_A_Redirect_To_A_Host_That_No_Name_Can_Be_The_Fetch_Fails()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Redirect("https://\u0378.example/"));

        // Act & Assert
        await Fetching(PageAt(host.Url("/"))).Assert.FailsWithAsync(ErrorCode.ConnectionFailed);
    }

    [Fact]
    public async Task Given_A_Loop_It_Is_Given_Up_At_Its_First_Turn()
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/a", SiteAnswers.Redirect("/b"))
            .Answer("/b", SiteAnswers.Redirect("/a#top"));

        // Act
        var error = await Fetching(PageAt(host.Url("/a"))).Assert.FailsWithAsync(ErrorCode.ConnectionFailed);

        // Assert
        error.Message.Should().Be("The site redirects in a circle");
        host.Paths.Should().Equal("/robots.txt", "/a", "/b");
    }

    [Theory]
    [InlineData("0;url=/next")]
    [InlineData("5; URL='/next'")]
    [InlineData("0.5 , url = \"/next\"")]
    [InlineData("1;/next")]
    public async Task Given_A_Refresh_Within_Five_Seconds_It_Counts_As_A_Redirect(string content)
    {
        // Arrange
        var quoted = content.Replace("'", "&#39;");
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Html($"<head><meta http-equiv=Refresh content='{quoted}'></head>"))
            .Answer("/next", SiteAnswers.Html(Pages.Page));

        // Act
        var outcome = await Fetcher.FetchAsync(PageAt(host.Url("/")), Ct);

        // Assert
        outcome.Page.FinalUrl.Should().Be(host.Url("/next"));
    }

    [Theory]
    [InlineData("6;url=/next")]
    [InlineData("0")]
    [InlineData("0;url=")]
    [InlineData("0;url=/")]
    [InlineData("soon;url=/next")]
    [InlineData("0;url=mailto:shop@shop.test")]
    [InlineData("0;url=shop-app://open")]
    [InlineData("0;url=javascript:void(0)")]
    public async Task Given_Another_Refresh_The_Page_Itself_Comes_Back(string content)
    {
        // Arrange
        var html = $"<meta http-equiv=\"refresh\" content=\"{content}\">{Pages.Page}";
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(html));

        // Act
        var outcome = await Fetcher.FetchAsync(PageAt(host.Url("/")), Ct);

        // Assert
        outcome.Page.FinalUrl.Should().Be(host.Url("/"));
        host.Paths.Should().Equal("/robots.txt", "/");
    }

    [Fact]
    public async Task Given_Two_Refreshes_In_A_Row_Only_The_First_Is_Followed()
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Html("<meta http-equiv=refresh content='0;url=/second'>"))
            .Answer("/second", SiteAnswers.Html("<meta http-equiv=refresh content='0;url=/third'>"));

        // Act
        var outcome = await Fetcher.FetchAsync(PageAt(host.Url("/")), Ct);

        // Assert
        outcome.Page.FinalUrl.Should().Be(host.Url("/second"));
    }

    [Theory]
    [InlineData("gzip")]
    [InlineData("x-gzip")]
    [InlineData("br")]
    [InlineData("zstd")]
    public async Task Given_A_Compressed_Page_It_Is_Unpacked(string encoding)
    {
        // Arrange
        var content = Encoding.UTF8.GetBytes(Pages.Page);
        var host = Site.NewHost().Answer("/", SiteAnswers.Compressed(content, encoding));

        // Act
        var outcome = await Fetcher.FetchAsync(PageAt(host.Url("/")), Ct);

        // Assert
        TextOf(outcome).Should().Be(Pages.Page);
    }

    [Theory]
    [InlineData("gzip")]
    [InlineData("x-gzip")]
    [InlineData("br")]
    [InlineData("zstd")]
    public async Task Given_A_Small_Answer_That_Unpacks_Beyond_The_Limit_It_Is_Too_Large(string encoding)
    {
        // Arrange
        var content = new byte[(FetchingFixture.MaxBodyMegabytes * Megabyte) + 1];
        var host = Site.NewHost().Answer("/", SiteAnswers.Compressed(content, encoding));

        // Act
        var error = await Fetching(PageAt(host.Url("/"))).Assert.FailsWithAsync(ErrorCode.TooLarge);

        // Assert
        error.Message.Should().Be("The page is larger than 1 MB");
    }

    [Fact]
    public async Task Given_A_Page_Right_At_The_Limit_It_Comes_Back()
    {
        // Arrange
        var content = new byte[FetchingFixture.MaxBodyMegabytes * Megabyte];
        var host = Site.NewHost().Answer("/", SiteAnswers.Bytes(content, "text/plain"));

        // Act
        var outcome = await Fetcher.FetchAsync(PageAt(host.Url("/")), Ct);

        // Assert
        outcome.Page.Body.Should().HaveCount(content.Length);
    }

    [Fact]
    public async Task Given_An_Endless_Page_It_Is_Left_At_The_Limit()
    {
        // Arrange
        var left = new TaskCompletionSource();
        var host = Site.NewHost().Answer("/", SiteAnswers.Endless(left));

        // Act
        await Fetching(PageAt(host.Url("/"))).Assert.FailsWithAsync(ErrorCode.TooLarge);
        await left.Task.WaitAsync(Ct);

        // Assert
        host.Paths.Should().Equal("/robots.txt", "/");
    }

    [Theory]
    [InlineData("image/png")]
    [InlineData("audio/mpeg")]
    [InlineData("video/mp4")]
    [InlineData("font/woff2")]
    [InlineData("application/zip")]
    [InlineData("Application/GZIP; x=y")]
    public async Task Given_A_File_That_Is_No_Page_It_Is_Refused_At_Its_Headers(string contentType)
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var host = Site.NewHost().Answer("/", SiteAnswers.HeadersOf(contentType, gate.Task));

        // Act
        var error = await Fetching(PageAt(host.Url("/"))).Assert.FailsWithAsync(ErrorCode.Unprocessable);

        // Assert
        error.Message.Should().Contain(MediaTypes.Of(contentType));
    }

    [Theory]
    [InlineData("application/pdf")]
    [InlineData("application/octet-stream")]
    [InlineData("application/vnd.openxmlformats-officedocument.wordprocessingml.document")]
    [InlineData("application/json")]
    [InlineData("application/rss+xml")]
    [InlineData("text/markdown")]
    [InlineData(null)]
    public async Task Given_A_Document_It_Comes_Back_As_It_Is(string? contentType)
    {
        // Arrange
        var content = Encoding.UTF8.GetBytes(Pages.Article);
        var host = Site.NewHost().Answer("/", SiteAnswers.Bytes(content, contentType));

        // Act
        var outcome = await Fetcher.FetchAsync(PageAt(host.Url("/")), Ct);

        // Assert
        outcome.Page.Body.Should().Equal(content);
        outcome.Page.ContentType.Should().Be(contentType);
        outcome.Attempts[0].Outcome.Should().Be(AttemptOutcome.Ok);
    }

    [Theory]
    [InlineData("text/html; charset=windows-1252", "windows-1252")]
    [InlineData("text/html; charset=\"Shift_JIS\"", "shift_jis")]
    [InlineData("text/html; charset=no-such-charset", null)]
    [InlineData("text/html; charset=utf-7", null)]
    [InlineData("text/html", null)]
    public async Task Given_A_Charset_In_The_Header_It_Is_Handed_On(string contentType, string? expected)
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Text(Pages.Page, contentType));

        // Act
        var outcome = await Fetcher.FetchAsync(PageAt(host.Url("/")), Ct);

        // Assert
        outcome.Page.DeclaredEncoding?.WebName.Should().Be(expected);
    }

    [Fact]
    public async Task Given_A_Page_Cut_Short_The_Fetch_Fails()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.CutShort());

        // Act
        var error = await Fetching(PageAt(host.Url("/"))).Assert.FailsWithAsync(ErrorCode.ConnectionFailed);

        // Assert
        error.Message.Should().Be($"The connection to {host.Name} ended before the page was complete");
    }

    [Fact]
    public async Task Given_An_Untrusted_Certificate_The_Fetch_Fails_On_It()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        var request = PageAt(host.SecureUrl("/")) with
        {
            Purpose = FetchPurpose.Sitemap
        };

        // Act
        await Fetching(request).Assert.FailsWithAsync(ErrorCode.TlsFailed);

        // Assert
        host.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_Skipped_Verification_An_Untrusted_Site_Answers_Over_Http2()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));

        // Act
        var outcome = await Fetcher.FetchAsync(InsecurePageAt(host.SecureUrl("/")), Ct);

        // Assert
        TextOf(outcome).Should().Be(Pages.Page);
        host.Requests[^1].Protocol.Should().Be("HTTP/2");
    }

    [Fact]
    public async Task Given_Verification_Skipped_Once_The_Next_Request_Checks_Again()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        await Fetcher.FetchAsync(InsecurePageAt(host.SecureUrl("/")), Ct);
        var request = PageAt(host.SecureUrl("/")) with
        {
            Purpose = FetchPurpose.Sitemap
        };

        // Act & Assert
        await Fetching(request).Assert.FailsWithAsync(ErrorCode.TlsFailed);
    }

    [Fact]
    public async Task Given_A_Site_That_Breaks_Http2_It_Is_Asked_Over_Http1()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.BrokenHttp2(SiteAnswers.Html(Pages.Page)));

        // Act
        var outcome = await Fetcher.FetchAsync(InsecurePageAt(host.SecureUrl("/")), Ct);
        var visits = host.Requests.Where(request => request.Path == "/");

        // Assert
        TextOf(outcome).Should().Be(Pages.Page);
        visits.Select(visit => visit.Protocol).Should().Equal("HTTP/2", "HTTP/1.1");
    }

    [Fact]
    public async Task Given_A_Delay_Of_The_Request_Two_Pages_Start_That_Far_Apart()
    {
        // Arrange
        var delay = TimeSpan.FromMilliseconds(400);
        var host = Site.NewHost()
            .Answer("/a", SiteAnswers.Html(Pages.Page))
            .Answer("/b", SiteAnswers.Html(Pages.Page));

        var needs = FetchNeeds.Plain with
        {
            HostDelay = delay
        };

        // Act
        await Task.WhenAll(
            Fetcher.FetchAsync(PageAt(host.Url("/a")) with { Needs = needs }, Ct),
            Fetcher.FetchAsync(PageAt(host.Url("/b")) with { Needs = needs }, Ct));

        var visits = host.Requests.Where(request => request.Path != "/robots.txt").ToList();
        var apart = TimeProvider.System.GetElapsedTime(visits[0].At, visits[1].At);

        // Assert
        apart.Should().BeGreaterThan(delay * 0.9);
    }

    [Fact]
    public async Task Given_Hosts_That_Redirect_To_Each_Other_Many_Fetches_At_Once_All_End()
    {
        // Arrange
        var left = Site.NewHost();
        var right = Site.NewHost();
        left.Answer("/go", SiteAnswers.Redirect(right.Url("/end"))).Answer("/end", SiteAnswers.Html(Pages.Page));
        right.Answer("/go", SiteAnswers.Redirect(left.Url("/end"))).Answer("/end", SiteAnswers.Html(Pages.Page));

        // Act
        var fetches = Enumerable.Range(0, 40)
            .Select(number => PageAt((number % 2 == 0 ? left : right).Url($"/go?n={number}")))
            .Select(request => Fetcher.FetchAsync(request, Ct));

        var outcomes = await Task.WhenAll(fetches);

        // Assert
        outcomes.Should().OnlyContain(outcome => outcome.Attempts[0].Outcome == AttemptOutcome.Ok);
    }

    private static RequestDelegate Twice(string header, string first, string second, int status) =>
        context =>
        {
            context.Response.StatusCode = status;
            context.Response.Headers[header] = new StringValues([first, second]);

            return Task.CompletedTask;
        };

    private static FetchRequest PlainPageAt(Uri url) =>
        PageAt(url) with
        {
            Needs = FetchNeeds.Plain with { Mode = BrowserMode.Never }
        };

    private static FetchRequest InsecurePageAt(Uri url) =>
        PageAt(url) with
        {
            SkipTls = true
        };

    // /0 redirects to /1 and so on
    private SiteHost ChainOf(int redirects)
    {
        var host = Site.NewHost().Answer($"/{redirects}", SiteAnswers.Html(Pages.Page));

        for (var step = 0; step < redirects; step++)
        {
            host.Answer($"/{step}", SiteAnswers.Redirect($"/{step + 1}"));
        }

        return host;
    }
}
