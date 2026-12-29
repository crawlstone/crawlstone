using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Jobs.Requests;

namespace Crawlstone.Engine.Tests.Jobs.Requests;

public class BatchUrlsTests : UnitTestBase
{
    [Fact]
    public void Given_Spellings_Of_One_Page_It_Is_Scraped_Once_As_First_Sent()
    {
        // Act
        var urls = BatchUrls.Of(
        [
            "https://www.shop.example/a/",
            "http://shop.example/a",
            "https://SHOP.example/a?utm_source=mail",
            "shop.example/a#top",
            "https://shop.example/b"
        ]);

        // Assert
        urls.Invalid.Should().BeEmpty();
        urls.Pages
            .Select(page => page.Url.AbsoluteUri)
            .Should().Equal("https://www.shop.example/a/", "https://shop.example/b");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("/only/a/path")]
    [InlineData("http://")]
    [InlineData("ftp://shop.example/a")]
    [InlineData("file:///etc/passwd")]
    [InlineData("https://name:password@shop.example/")]
    [InlineData("https://shop.example/#/a\0b")]
    public void Given_What_No_Page_Can_Have_The_Rest_Is_Still_Read(string? text)
    {
        // Act
        var urls = BatchUrls.Of(["https://shop.example/a", text!]);

        // Assert
        urls.Pages.Should().ContainSingle();
        urls.Invalid.Should().ContainSingle();
        urls.Invalid[0].Index.Should().Be(1);
        urls.Invalid[0].Text.Should().Be(text ?? "");
    }

    [Fact]
    public void Given_Many_Invalid_Ones_The_Refusal_Counts_All_And_Names_The_First()
    {
        // Arrange
        var urls = BatchUrls.Of([.. Enumerable.Repeat("/a", 200)]);

        // Act
        var thrown = Record.Exception(urls.EnsureValid);

        // Assert
        thrown.Should().BeOfType<CrawlstoneException>();
        var error = ((CrawlstoneException)thrown!).Error;
        error.Code.Should().Be(ErrorCode.InvalidRequest);
        error.Message.Should().Contain("200");
        error.Details.Should().HaveCount(50);
        error.Details.Should().ContainKey("urls[0]");
    }
}
