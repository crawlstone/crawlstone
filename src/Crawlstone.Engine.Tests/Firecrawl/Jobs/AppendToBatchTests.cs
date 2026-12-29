using Crawlstone.Engine.Tests.Firecrawl.Support;
using Crawlstone.Engine.Tests.Infrastructure.Errors.Support;
using Crawlstone.Engine.Tests.Jobs.Support;

namespace Crawlstone.Engine.Tests.Firecrawl.Jobs;

public class AppendToBatchTests(JobsFixture fixture) : CompatJobsTestBase(fixture)
{
    [Fact]
    public async Task Given_A_Batch_That_Runs_It_Gets_The_Addresses_It_Does_Not_Have()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var held = new HeldPages(expected: 1);
        var site = NewSite();
        site.Answer = held.AnswerAsync;
        var id = await StartedAsync(Batches, new { urls = site.Urls(2), maxConcurrency = 1 }, key);

        // Act
        var result = await StartAsync(Batches, new { urls = site.Urls(4), appendToId = id }, key);
        held.Open();
        await WaitForEndAsync(id);
        var status = await GetAsync($"{Batches}/{id}", key);
        var ends = await EndsOfAsync(id);

        // Assert
        IdOf(result).Should().Be(id);
        Body(result)["warning"]!.GetValue<string>().Should().Contain("`appendToId`");
        SourcesOf(status).Should().Equal(site.Urls(4));
        ends.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_Batch_That_Has_Ended_It_Is_Refused()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var id = await EndedAsync(Batches, new { urls = NewSite().Urls(1) }, key);

        // Act
        var result = await StartAsync(Batches, new { urls = NewSite().Urls(1), appendToId = id }, key, 400);

        // Assert
        result.Assert.CompatRefusal("appendToId");
    }

    [Fact]
    public async Task Given_A_Lockdown_The_Batch_Was_Not_Started_With_It_Is_Refused()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var site = HeldSite();
        var id = await StartedAsync(Batches, new { urls = site.Urls(1) }, key);

        // Act
        var result = await StartAsync(
            Batches, new { urls = site.Urls(3), appendToId = id, lockdown = true }, key, 400);
        var pages = await PagesOfAsync(id);

        // Assert
        result.Assert.CompatRefusal("lockdown");
        pages.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_Batch_Of_Another_Key_It_Is_Not_Found_And_Stays_As_It_Is()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var other = await IssueKeyAsync(Job.OtherKeyName);
        var site = HeldSite();
        var id = await StartedAsync(Batches, new { urls = site.Urls(1) }, key);

        // Act
        var result = await StartAsync(Batches, new { urls = site.Urls(3), appendToId = id }, other, 404);
        var pages = await PagesOfAsync(id);

        // Assert
        result.Assert.CompatError("NOT_FOUND");
        pages.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_Crawl_It_Is_Not_Found()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var site = HeldSite();
        var id = await StartedAsync(Crawls, new { url = site.Url("/"), sitemap = "skip" }, key);

        // Act
        var result = await StartAsync(Batches, new { urls = site.Urls(1), appendToId = id }, key, 404);

        // Assert
        result.Assert.CompatError("NOT_FOUND");
    }

    [Fact]
    public async Task Given_More_Addresses_Than_A_Batch_Can_Have_None_Is_Added()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var site = HeldSite();
        var id = await StartedAsync(Batches, new { urls = new[] { site.Url("/first") } }, key);

        // Act
        var result = await StartAsync(Batches, new { urls = site.Urls(10_000), appendToId = id }, key, 400);
        var pages = await PagesOfAsync(id);

        // Assert
        result.Assert.CompatRefusal("urls");
        pages.Should().ContainSingle();
    }
}
