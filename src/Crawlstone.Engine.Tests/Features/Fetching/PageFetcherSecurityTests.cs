using System.Net;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Features.Fetching.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;
using Crawlstone.Engine.Tests.Testing.Security;
using Crawlstone.Engine.Tests.Testing.Site;

namespace Crawlstone.Engine.Tests.Features.Fetching;

public class PageFetcherSecurityTests(FetchingFixture fixture) : FetchingTestBase(fixture)
{
    private static readonly IPAddress Public = IPAddress.Parse("93.184.215.14");

    public static TheoryData<string> Refused => RefusedHosts.All;

    [Theory]
    [MemberData(nameof(Refused))]
    public async Task Given_A_Refused_Host_It_Is_Not_Fetched(string host)
    {
        // Arrange
        var url = new Uri($"http://{host}:{Site.Port}/direct");

        // Act
        await Fetching(PageAt(url)).Assert.FailsWithAsync(ErrorCode.BlockedAddress);

        // Assert
        Site.Requests.Should().NotContain(request => request.Path == "/direct");
    }

    [Theory]
    [MemberData(nameof(Refused))]
    public async Task Given_A_Redirect_To_A_Refused_Host_It_Is_Not_Followed(string host)
    {
        // Arrange
        var target = new Uri($"http://{host}:{Site.Port}/redirected");
        var start = Site.NewHost().Answer("/", SiteAnswers.Redirect(target));

        // Act
        await Fetching(PageAt(start.Url("/"))).Assert.FailsWithAsync(ErrorCode.BlockedAddress);

        // Assert
        start.Paths.Should().Contain("/");
        Site.Requests.Should().NotContain(request => request.Path == "/redirected");
    }

    [Fact]
    public async Task Given_A_Refresh_To_A_Refused_Host_It_Is_Not_Followed()
    {
        // Arrange
        var target = $"http://127.0.0.1:{Site.Port}/refreshed";
        var page = $"<meta http-equiv=\"refresh\" content=\"0;url={target}\">{Pages.Page}";
        var start = Site.NewHost().Answer("/", SiteAnswers.Html(page));

        // Act
        await Fetching(PageAt(start.Url("/"))).Assert.FailsWithAsync(ErrorCode.BlockedAddress);

        // Assert
        Site.Requests.Should().NotContain(request => request.Path == "/refreshed");
    }

    [Fact]
    public async Task Given_A_Name_With_A_Private_Address_It_Is_Not_Fetched()
    {
        // Arrange
        Site.Resolver.Answer("inside.example", [IPAddress.Loopback]);
        var url = new Uri($"http://inside.example:{Site.Port}/inside");

        // Act
        await Fetching(PageAt(url)).Assert.FailsWithAsync(ErrorCode.BlockedAddress);

        // Assert
        Site.Requests.Should().NotContain(request => request.Path == "/inside");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Given_A_Name_That_Turns_Private_Between_Check_And_Connect_It_Is_Not_Reached(int publicAnswers)
    {
        // Arrange
        var name = $"rebinding-{publicAnswers}.example";
        var answers = Enumerable.Repeat<IPAddress[]>([Public], publicAnswers).Append([IPAddress.Loopback]).ToArray();
        Site.Resolver.Answer(name, answers);
        var request = PageAt(new Uri($"http://{name}:{Site.Port}/rebound")) with
        {
            Purpose = FetchPurpose.Sitemap
        };

        // Act
        await Fetching(request).Assert.FailsWithAsync(ErrorCode.BlockedAddress);

        // Assert
        Site.Resolver.Lookups.Count(lookup => lookup == name).Should().Be(publicAnswers + 1);
        Site.Requests.Should().NotContain(visit => visit.Path == "/rebound");
    }

    [Theory]
    [InlineData("file:///etc/passwd")]
    [InlineData("ftp://shop.test/file")]
    [InlineData("gopher://shop.test/1")]
    [InlineData("data:text/html,hello")]
    public async Task Given_Another_Scheme_It_Is_Refused_At_The_Start_And_After_A_Redirect(string address)
    {
        // Arrange
        var start = Site.NewHost().Answer("/", SiteAnswers.Redirect(address));

        // Act & Assert
        await Fetching(PageAt(new Uri(address))).Assert.FailsWithAsync(ErrorCode.BlockedAddress);
        await Fetching(PageAt(start.Url("/"))).Assert.FailsWithAsync(ErrorCode.BlockedAddress);
    }

    [Fact]
    public async Task Given_Credentials_And_A_Redirect_To_Another_Host_They_Stay_Behind()
    {
        // Arrange
        var end = Site.NewHost().Answer("/end", SiteAnswers.Html(Pages.Page));
        var start = Site.NewHost()
            .Answer("/", SiteAnswers.Redirect("/same"))
            .Answer("/same", SiteAnswers.Redirect(end.Url("/end")));

        var request = PageAt(start.Url("/")) with
        {
            Headers = new Dictionary<string, string>
            {
                ["authorization"] = $"Bearer {Pages.Secret}",
                ["Cookie"] = $"session={Pages.Secret}",
                ["X-Api-Key"] = Pages.Secret,
                ["Accept-Language"] = "de-AT"
            }
        };

        // Act
        await Fetcher.FetchAsync(request, Ct);
        var same = start.Requests.Single(visit => visit.Path == "/same");
        var other = end.Requests.Single(visit => visit.Path == "/end");

        // Assert
        same.Header("X-Api-Key").Should().Be(Pages.Secret);
        same.Header("Authorization").Should().Be($"Bearer {Pages.Secret}");
        same.Header("Cookie").Should().Be($"session={Pages.Secret}");

        other.Header("Cookie").Should().BeNull();
        other.Header("X-Api-Key").Should().BeNull();
        other.Header("Authorization").Should().BeNull();
        other.Header("Accept-Language").Should().Be("de-AT");
    }

    [Fact]
    public async Task Given_A_Header_With_A_Line_Break_Nothing_Is_Sent()
    {
        // Arrange
        var host = Site.NewHost();
        var request = PageAt(host.Url("/")) with
        {
            Headers = new Dictionary<string, string>
            {
                ["X-Note"] = "a\r\nX-Smuggled: 1"
            }
        };

        // Act
        await Fetching(request).Assert.FailsWithAsync(ErrorCode.InvalidRequest);

        // Assert
        host.Paths.Should().NotContain("/");
    }

    [Fact]
    public async Task Given_A_Redirect_With_Credentials_In_Its_Address_They_Are_Neither_Sent_Nor_Shown()
    {
        // Arrange
        var end = Site.NewHost().Answer("/end", SiteAnswers.Html(Pages.Page));
        var target = $"http://user:{Pages.Secret}@{end.Name}:{Site.Port}/end";
        var start = Site.NewHost().Answer("/", SiteAnswers.Redirect(target));

        // Act
        var outcome = await Fetcher.FetchAsync(PageAt(start.Url("/")), Ct);

        // Assert
        outcome.Page.FinalUrl.Should().Be(end.Url("/end"));
        end.Requests[^1].Header("Authorization").Should().BeNull();
    }
}
