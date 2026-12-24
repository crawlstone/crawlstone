using Crawlstone.Engine.Features.Fetching.Judging;
using Crawlstone.Engine.Tests.Features.Fetching.Support;

namespace Crawlstone.Engine.Tests.Features.Fetching.Judging;

public class ConsentPageTests : UnitTestBase
{
    private FetchingTestData Pages => Data.Of<FetchingTestData>();

    [Theory]
    [InlineData("https://paper.example/", "https://paper.example/consent/tcf/")]
    [InlineData("https://paper.example/a?b=1", "https://paper.example/Consent")]
    [InlineData("https://paper.example/", "https://paper.example/misc/zustimmung/choice.html?from=https%3A%2F%2Fpaper.example%2F")]
    [InlineData("https://www.search.example/", "https://consent.search.example/m?continue=https://www.search.example/")]
    [InlineData("https://paper.example/", "https://myprivacy.publisher.example/choice")]
    public void Given_An_Address_That_Led_To_One_For_Consent_The_Page_Asks_For_It(string asked, string reached)
    {
        // Arrange
        var page = FetchedPages.Html(Pages.Notice) with
        {
            FinalUrl = new Uri(reached)
        };

        // Act
        var isConsent = PageJudge.IsConsent(new Uri(asked), page);

        // Assert
        isConsent.Should().BeTrue();
    }

    [Theory]
    [InlineData("https://paper.example/consent/", "https://paper.example/consent/tcf/")]
    [InlineData("https://consent.example/", "https://consent.example/about")]
    [InlineData("https://paper.example/", "https://paper.example/informed-consent-in-medicine")]
    [InlineData("https://paper.example/", "https://paper.example/?topic=consent")]
    [InlineData("https://paper.example/", "https://paper.example/home")]
    public void Given_An_Address_That_Is_Not_For_Consent_The_Page_Is_What_Was_Asked_For(string asked, string reached)
    {
        // Arrange
        var page = FetchedPages.Html(Pages.Notice) with
        {
            FinalUrl = new Uri(reached)
        };

        // Act
        var isConsent = PageJudge.IsConsent(new Uri(asked), page);

        // Assert
        isConsent.Should().BeFalse();
    }

    [Fact]
    public void Given_A_Chapter_About_Consent_Behind_A_Redirect_It_Is_A_Page()
    {
        // Arrange
        var asked = new Uri("https://law.example/art-7");
        var page = FetchedPages.Html(Pages.Page) with
        {
            FinalUrl = new Uri("https://law.example/gdpr/consent/")
        };

        // Act
        var isConsent = PageJudge.IsConsent(asked, page);

        // Assert
        isConsent.Should().BeFalse();
    }
}
