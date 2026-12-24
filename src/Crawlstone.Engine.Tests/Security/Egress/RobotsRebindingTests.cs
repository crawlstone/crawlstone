using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Features.Fetching.Support;
using Crawlstone.Engine.Tests.Security.Egress.Support;
using Crawlstone.Engine.Tests.Testing.Assertions;

namespace Crawlstone.Engine.Tests.Security.Egress;

public class RobotsRebindingTests(FetchingFixture fixture) : FetchingTestBase(fixture)
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Given_A_Name_That_Turns_Private_Before_Its_Robots_Txt_Neither_File_Nor_Page_Is_Asked(int checks)
    {
        // Arrange
        var name = $"rules-{checks}.example";
        Site.Resolver.AnswerPrivate(name, afterPublic: checks);
        var fetch = Fetching(PageAt(Site.InsideAt(name, "page")));

        // Act
        await fetch.Assert.ThrowsAsync<CrawlstoneException>();

        // Assert
        Site.Resolver.CountOf(name).Should().Be(checks + 1);
        Site.Requests.Should().NotContain(request => request.Host == name);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Given_A_Name_That_Turned_Private_Since_Its_Robots_Txt_The_Page_Is_Not_Asked(int checks)
    {
        // Arrange
        var name = $"known-{checks}.example";
        var inside = Site.InsideAt(name, "page");
        Site.Resolver.AnswerPrivate(name, afterPublic: checks);
        await Fixture.KnowRobotsOfAsync(inside, Ct);

        // Act
        await Fetching(PageAt(inside)).Assert.FailsWithAsync(ErrorCode.BlockedAddress);

        // Assert
        Site.Resolver.CountOf(name).Should().Be(checks + 1);
        Site.Requests.Should().NotContain(request => request.Host == name);
    }
}
