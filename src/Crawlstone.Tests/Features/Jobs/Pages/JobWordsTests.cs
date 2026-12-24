using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Features.Jobs.Pages;
using FluentAssertions;

namespace Crawlstone.Tests.Features.Jobs.Pages;

public sealed class JobWordsTests
{
    [Theory]
    [InlineData("https://docs.example/", "docs.example")]
    [InlineData("https://docs.example/guides/start", "docs.example/guides/start")]
    [InlineData("https://docs.example/?lang=de", "docs.example/?lang=de")]
    public void Given_A_Crawl_Its_Name_Is_Where_It_Starts(string url, string expected)
    {
        var name = JobWords.NameOf(JobKind.Crawl, new Uri(url), "docs.example");

        name.Should().Be(expected);
    }

    [Fact]
    public void Given_A_Batch_Its_Name_Is_The_Site_Of_Its_First_Page()
    {
        var name = JobWords.NameOf(JobKind.Batch, url: null, "shop.example");

        name.Should().Be("shop.example");
    }

    [Fact]
    public void Given_A_Batch_Without_A_Page_It_Has_No_Address()
    {
        var name = JobWords.NameOf(JobKind.Batch, url: null, host: null);

        name.Should().Be("No address");
    }
}
