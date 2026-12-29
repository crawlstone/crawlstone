using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Firecrawl.Support;
using Crawlstone.Engine.Tests.Jobs.Support;

namespace Crawlstone.Engine.Tests.Firecrawl.Jobs;

public class CompatJobErrorsTests(JobsFixture fixture) : CompatJobsTestBase(fixture)
{
    [Fact]
    public async Task Tells_The_Pages_That_Failed_With_Firecrawls_Codes()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var site = NewSite();
        site.Answer = FailOn("/2", ErrorCode.Unprocessable);
        var id = await EndedAsync(Batches, new { urls = site.Urls(3) }, key);

        // Act
        var result = await GetAsync($"{Batches}/{id}/errors", key);
        var error = Body(result)["errors"]!.AsArray().Single()!;

        // Assert
        MembersOf(result).Should().BeEquivalentTo("success", "errors", "robotsBlocked");
        error["url"]!.GetValue<string>().Should().Be(site.Url("/2"));
        error["error"]!.GetValue<string>().Should().Be("Broken on purpose.");
        error["code"]!.GetValue<string>().Should().Be("UNPROCESSABLE");
        error["id"]!.GetValue<string>().Should().NotBeEmpty();
        error["timestamp"]!.GetValue<string>().Should().EndWith("Z");
        Body(result)["robotsBlocked"]!.AsArray().Should().BeEmpty();
    }

    // As Firecrawl does: a link to a homepage says nothing about the site it leads to
    [Fact]
    public async Task Given_External_Links_The_Homepages_Of_Other_Sites_Are_Left_Out_And_Told()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var site = NewSite();
        var other = NewSite();
        var moved = NewSite();
        moved.Answer = (request, _) => Task.FromResult(ScriptedSite.PageOf(request.Url) with
        {
            FinalUrl = new Uri(other.Url("/?from=moved"))
        });
        site.Links(("/", [other.Url("/"), other.Url("/a"), moved.Url("/b"), "/c"]), ("/c", [other.Url("/")]));
        var body = new { url = site.Url("/"), sitemap = "skip", allowExternalLinks = true, limit = 4 };
        var id = await EndedAsync(Crawls, body, key);

        // Act
        var status = await GetAsync($"{Crawls}/{id}", key);
        var result = await GetAsync($"{Crawls}/{id}/errors", key);
        var errors = Body(result)["errors"]!.AsArray();

        // Assert
        SourcesOf(status).Should().BeEquivalentTo(site.Url("/"), site.Url("/c"), other.Url("/a"));
        other.Paths.Should().Equal("/a");
        errors.Select(error => error!["url"]!.GetValue<string>()).Should().Equal(other.Url("/"), moved.Url("/b"));
        errors.Should().OnlyContain(error => error!["code"]!.GetValue<string>() == "EXTERNAL_LINK");
    }

    // They are told up to 1,000, and those told already take no place of a new one
    [Fact]
    public async Task Given_Room_For_One_More_Homepage_A_Page_That_Repeats_The_Others_First_Adds_It()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var site = NewSite();
        string[] known = [.. Enumerable.Range(1, 999).Select(number => $"https://{number}.{site.Host}.example/")];
        var added = $"https://new.{site.Host}.example/";
        site.Links(("/", [.. known, "/c"]), ("/c", [.. known, added]));
        var body = new { url = site.Url("/"), sitemap = "skip", allowExternalLinks = true, limit = 4 };
        var id = await EndedAsync(Crawls, body, key);

        // Act
        var result = await GetAsync($"{Crawls}/{id}/errors", key);
        var errors = Body(result)["errors"]!.AsArray();

        // Assert
        errors.Should().HaveCount(1_000);
        errors.Should().Contain(error => error!["url"]!.GetValue<string>() == added);
    }

    [Fact]
    public async Task Given_A_Page_Of_A_Batch_Robots_Txt_Closes_It_Is_No_Error_But_Blocked()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var site = NewSite();
        site.Answer = FailOn("/2", ErrorCode.RobotsDenied);
        var id = await EndedAsync(Batches, new { urls = site.Urls(3) }, key);

        // Act
        var result = await GetAsync($"{Batches}/{id}/errors", key);

        // Assert
        Body(result)["errors"]!.AsArray().Should().BeEmpty();
        Body(result)["robotsBlocked"]!.AsArray().GetValues<string>().Should().Equal(site.Url("/2"));
    }

    [Fact]
    public async Task Given_A_Page_Of_A_Crawl_Robots_Txt_Closes_It_Is_No_Error_But_Blocked()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var site = NewSite();
        site.Answer = (request, _) =>
            request.Url.AbsolutePath is "/b"
                ? throw new CrawlstoneException(new CrawlstoneError(ErrorCode.RobotsDenied, "Not for robots."))
                : Task.FromResult(ScriptedSite.LinkingPage(request.Url, "/a", "/b"));
        var id = await EndedAsync(Crawls, new { url = site.Url("/"), sitemap = "skip" }, key);

        // Act
        var errors = await GetAsync($"{Crawls}/{id}/errors", key);
        var status = await GetAsync($"{Crawls}/{id}", key);

        // Assert
        Body(errors)["errors"]!.AsArray().Should().BeEmpty();
        Body(errors)["robotsBlocked"]!.AsArray().GetValues<string>().Should().Equal(site.Url("/b"));
        Body(status)["total"]!.GetValue<int>().Should().Be(2);
        Body(status)["completed"]!.GetValue<int>().Should().Be(2);
    }

    [Fact]
    public async Task Given_More_Errors_Than_The_Native_Api_Lists_At_Once_All_Are_Told()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var site = NewSite();
        site.Answer = (_, _) => throw new CrawlstoneException(
            new CrawlstoneError(ErrorCode.TlsFailed, "Broken on purpose."));
        var id = await EndedAsync(Batches, new { urls = site.Urls(201) }, key);

        // Act
        var result = await GetAsync($"{Batches}/{id}/errors", key);

        // Assert
        Body(result)["errors"]!.AsArray().Should().HaveCount(201);
    }
}
