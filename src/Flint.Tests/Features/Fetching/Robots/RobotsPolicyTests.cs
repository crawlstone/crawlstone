using Flint.Features.Fetching;
using Flint.Features.Fetching.Robots;
using Flint.Infrastructure.Errors;
using Flint.Tests.Features.Fetching.Support;
using Flint.Tests.Testing.Assertions;
using Flint.Tests.Testing.Options;
using Flint.Tests.Testing.Site;
using Microsoft.Extensions.DependencyInjection;

namespace Flint.Tests.Features.Fetching.Robots;

public class RobotsPolicyTests(FetchingFixture fixture) : FetchingTestBase(fixture)
{
    private const string Everything = "User-agent: *\nDisallow: /";

    [Fact]
    public async Task Given_A_Disallowed_Page_It_Is_Not_Asked_For()
    {
        // Arrange
        var host = Site.NewHost()
            .Robots("User-agent: *\nDisallow: /private")
            .Answer("/private", SiteAnswers.Html(Pages.Page));

        // Act
        var error = await Fetching(PageAt(host.Url("/private"))).Assert.FailsWithAsync(ErrorCode.RobotsDenied);

        // Assert
        host.Paths.Should().Equal("/robots.txt");
        error.Message.Should().Be($"The robots.txt of {host.Name} asks FlintBot not to fetch this page");
    }

    [Fact]
    public async Task Given_A_Redirect_To_Another_Host_Its_Robots_Txt_Decides()
    {
        // Arrange
        var end = Site.NewHost().Robots(Everything).Answer("/end", SiteAnswers.Html(Pages.Page));
        var start = Site.NewHost().Answer("/", SiteAnswers.Redirect(end.Url("/end")));

        // Act
        await Fetching(PageAt(start.Url("/"))).Assert.FailsWithAsync(ErrorCode.RobotsDenied);

        // Assert
        end.Paths.Should().Equal("/robots.txt");
    }

    [Fact]
    public async Task Given_A_Refresh_To_Another_Host_Its_Robots_Txt_Decides()
    {
        // Arrange
        var end = Site.NewHost().Robots(Everything);
        var start = Site.NewHost()
            .Answer("/", SiteAnswers.Html($"<meta http-equiv=refresh content='0;url={end.Url("/end")}'>"));

        // Act
        await Fetching(PageAt(start.Url("/"))).Assert.FailsWithAsync(ErrorCode.RobotsDenied);

        // Assert
        end.Paths.Should().Equal("/robots.txt");
    }

    [Theory]
    [InlineData(400)]
    [InlineData(401)]
    [InlineData(403)]
    [InlineData(404)]
    [InlineData(410)]
    public async Task Given_A_Robots_Txt_The_Site_Does_Not_Have_Everything_Is_Allowed(int status)
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/", SiteAnswers.Html(Pages.Page))
            .Answer("/robots.txt", SiteAnswers.Text(Everything, status: status));

        // Act
        var outcome = await Fetcher.FetchAsync(PageAt(host.Url("/")), Ct);

        // Assert
        outcome.Page.StatusCode.Should().Be(200);
    }

    [Theory]
    [InlineData(429)]
    [InlineData(500)]
    [InlineData(503)]
    public async Task Given_A_Robots_Txt_The_Site_Fails_To_Send_Nothing_Is_Allowed(int status)
    {
        // Arrange
        var host = Site.NewHost().Answer("/robots.txt", SiteAnswers.Status(status));

        // Act
        var error = await Fetching(PageAt(host.Url("/"))).Assert.FailsWithAsync(ErrorCode.RobotsDenied);

        // Assert
        host.Paths.Should().Equal("/robots.txt");
        error.Message.Should().Contain($"robots.txt answered {status}");
    }

    [Fact]
    public async Task Given_A_Connection_That_Breaks_On_Robots_Txt_Nothing_Is_Allowed()
    {
        // Arrange
        var host = Site.NewHost().Answer("/robots.txt", SiteAnswers.Reset());

        // Act
        var error = await Fetching(PageAt(host.Url("/"))).Assert.FailsWithAsync(ErrorCode.RobotsDenied);

        // Assert
        host.Paths.Should().NotContain("/");
        error.Message.Should().StartWith("robots.txt could not be read");
    }

    [Fact]
    public async Task Given_A_Robots_Txt_Behind_A_Redirect_It_Is_Read_There()
    {
        // Arrange
        var other = Site.NewHost().Answer("/rules.txt", SiteAnswers.Text(Everything));
        var host = Site.NewHost().Answer("/robots.txt", SiteAnswers.Redirect(other.Url("/rules.txt")));

        // Act
        await Fetching(PageAt(host.Url("/"))).Assert.FailsWithAsync(ErrorCode.RobotsDenied);

        // Assert
        other.Paths.Should().Equal("/rules.txt");
    }

    [Fact]
    public async Task Given_A_Huge_Robots_Txt_Its_Beginning_Counts()
    {
        // Arrange
        var filler = string.Concat(Enumerable.Repeat("# nothing to see here\n", 40_000));
        var host = Site.NewHost().Robots($"User-agent: *\nDisallow: /early\n{filler}Disallow: /late\n");

        // Act
        var early = await CheckAsync(host.Url("/early"));
        var late = await CheckAsync(host.Url("/late"));

        // Assert
        late.IsAllowed.Should().BeTrue();
        early.IsAllowed.Should().BeFalse();
    }

    [Fact]
    public async Task Given_A_Robots_Txt_With_A_Nul_Character_Its_Rules_Are_Kept()
    {
        // Arrange
        var host = Site.NewHost().Robots("User-agent: *\n\0Disallow: /a\nDisallow: /b\0");

        // Act
        var verdict = await CheckAsync(host.Url("/a"));

        // Assert
        verdict.IsAllowed.Should().BeFalse();
    }

    [Fact]
    public async Task Given_Many_Pages_At_Once_Robots_Txt_Is_Asked_For_Once()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        var fetches = Enumerable
            .Range(0, 20)
            .Select(number => Fetcher.FetchAsync(PageAt(host.Url($"/?n={number}")), Ct));

        // Act
        await Task.WhenAll(fetches);

        // Assert
        host.Paths.Count(path => path == "/robots.txt").Should().Be(1);
    }

    [Theory]
    [InlineData(404, 23 * 60, 1)]
    [InlineData(404, 25 * 60, 2)]
    [InlineData(503, 9, 1)]
    [InlineData(503, 11, 2)]
    public async Task Given_An_Answer_It_Is_Kept_A_Day_And_A_Failure_Ten_Minutes(int status, int minutes, int asked)
    {
        // Arrange
        var host = Site.NewHost().Answer("/robots.txt", SiteAnswers.Status(status));
        await CheckAsync(host.Url("/"));

        // Act
        Fixture.Clock.Advance(TimeSpan.FromMinutes(minutes));
        await CheckAsync(host.Url("/"));

        // Assert
        host.Paths.Should().HaveCount(asked);
    }

    [Fact]
    public async Task Given_A_Crawl_Delay_It_Reaches_The_Gate()
    {
        // Arrange
        var host = Site.NewHost()
            .Robots("User-agent: *\nCrawl-delay: 0.5")
            .Answer("/", SiteAnswers.Html(Pages.Page));

        // Act
        await Fetcher.FetchAsync(PageAt(host.Url("/?n=1")), Ct);
        await Fetcher.FetchAsync(PageAt(host.Url("/?n=2")), Ct);
        var visits = host.Requests.Where(request => request.Path != "/robots.txt").ToList();
        var apart = TimeProvider.System.GetElapsedTime(visits[0].At, visits[1].At);

        // Assert
        apart.Should().BeGreaterThan(TimeSpan.FromMilliseconds(450));
    }

    [Fact]
    public async Task Given_Robots_Switched_Off_The_File_Is_Not_Even_Asked_For()
    {
        // Arrange
        var host = Site.NewHost().Robots(Everything);
        var options = new FixedOptions<FetchingOptions>(new FetchingOptions
        {
            RespectRobots = false
        });

        var policy = ActivatorUtilities.CreateInstance<RobotsPolicy>(Host.Services, options);

        // Act
        var verdict = await policy.CheckAsync(host.Url("/"), new RobotsAccess(Egress.Direct, SkipTls: false), Ct);

        // Assert
        host.Requests.Should().BeEmpty();
        verdict.IsAllowed.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Sitemap_Robots_Txt_Is_Left_Alone()
    {
        // Arrange
        var host = Site.NewHost()
            .Robots(Everything)
            .Answer("/sitemap.xml.gz", SiteAnswers.Bytes([31, 139], "application/gzip"));

        var request = PageAt(host.Url("/sitemap.xml.gz")) with
        {
            Purpose = FetchPurpose.Sitemap
        };

        // Act
        var outcome = await Fetcher.FetchAsync(request, Ct);

        // Assert
        outcome.Page.Body.Should().HaveCount(2);
        host.Paths.Should().Equal("/sitemap.xml.gz");
    }

    [Fact]
    public async Task Given_An_Untrusted_Site_Its_Failed_Answer_Does_Not_Bind_A_Caller_That_Skips_The_Check()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        await Fetching(PageAt(host.SecureUrl("/"))).Assert.FailsWithAsync(ErrorCode.RobotsDenied);
        var request = PageAt(host.SecureUrl("/")) with
        {
            SkipTls = true
        };

        // Act
        var outcome = await Fetcher.FetchAsync(request, Ct);

        // Assert
        outcome.Page.StatusCode.Should().Be(200);
    }

    private Task<RobotsVerdict> CheckAsync(Uri url) =>
        Host.Services
            .GetRequiredService<RobotsPolicy>()
            .CheckAsync(url, new RobotsAccess(Egress.Direct, SkipTls: false), Ct);
}
