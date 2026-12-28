using System.Text;
using Crawlstone.Engine.ApiKeys.Requests;
using Crawlstone.Engine.Infrastructure.Blobs;
using Crawlstone.Engine.Jobs.Options;
using Crawlstone.Engine.Jobs.Pages;
using Crawlstone.Engine.Scrape.Files;
using Crawlstone.Engine.Scrape.Results;
using Crawlstone.Engine.Tests.ApiKeys.Support;
using Crawlstone.Engine.Tests.Jobs.Support;

namespace Crawlstone.Engine.Tests.Jobs.Runs;

// The screenshots and PDFs of a job's pages
public class JobFilesTests(JobsFixture fixture) : JobsTestBase(fixture)
{
    private IBlobStore Blobs => Service<IBlobStore>();

    [Fact]
    public async Task Given_Pages_With_Files_Their_Links_Are_Whole_And_Tell_When_They_Go()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var (id, _) = await GivenJobWithFilesAsync(key);
        var job = await Reader.GetAsync(id, Member, Ct);

        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url($"/api/v1/jobs/{id}/pages").QueryString("include", "content");
            scenario.WithBearer(key.Secret);
        });

        // Assert
        var content = Body(result)["items"]![0]!["content"]!;
        content["screenshot"]!["url"]!.GetValue<string>().Should().StartWith("http://localhost/files/");
        content["screenshot"]!["expiresAt"]!.GetValue<DateTimeOffset>().Should().Be(job.ExpiresAt!.Value);
        content["actions"]!["pdfs"]![0]!["url"]!.GetValue<string>().Should().StartWith("http://localhost/files/");
        content["actions"]!["pdfs"]![0]!["expiresAt"]!.GetValue<DateTimeOffset>().Should().Be(job.ExpiresAt!.Value);
    }

    [Fact]
    public async Task Given_Files_That_Would_Go_Earlier_They_Live_As_Long_As_The_Results()
    {
        // Arrange
        var key = await IssueKeyAsync(Job.KeyName);
        var (_, tokens) = await GivenJobWithFilesAsync(key);

        // Act
        Fixture.Clock.Advance(TimeSpan.FromHours(2));
        var whileKept = await CountAsync(tokens);
        Fixture.Clock.Advance(TimeSpan.FromHours(new JobsOptions().RetentionHours));
        await Sweep.SweepAsync(Ct);
        var afterwards = await CountAsync(tokens);

        // Assert
        whileKept.Should().Be(2);
        afterwards.Should().Be(0);
    }

    [Fact]
    public async Task Given_A_Script_That_Returns_A_Null_Character_The_Page_Is_Saved_With_It()
    {
        // Arrange
        var value = JsonOf("a\0b");
        var site = NewSite();
        site.Answer = (request, _) => Task.FromResult(ScriptedSite.PageOf(request.Url, title: "a\0b") with
        {
            Actions = new ActionOutputs { Scripts = [new ScriptResult("string", value)] }
        });

        // Act
        var id = await StartAsync(Batch(site.Url("/a")));
        var job = await WaitForEndAsync(id);
        var pages = await Reader.ListPagesAsync(id, new JobPageFilter(Include: JobPageExtra.Content), Member, Ct);

        // Assert
        job.Completed.Should().Be(1);
        pages.Items[0].Content!.Actions!.Scripts[0].Value!.Value.GetString().Should().Be("a\0b");
    }

    private static System.Text.Json.JsonElement JsonOf(string text) =>
        System.Text.Json.JsonSerializer.SerializeToElement(text);

    // A screenshot and a PDF, as the scraper leaves them: for an hour
    private async Task<(Guid Id, string[] Tokens)> GivenJobWithFilesAsync(IssuedApiKey key)
    {
        var expiresAt = Fixture.Clock.GetUtcNow().AddHours(1);
        string[] tokens = [await SaveAsync(expiresAt), await SaveAsync(expiresAt)];
        BlobLink[] links = [.. tokens.Select(token => new BlobLink(GetFileEndpoint.PathOf(token), expiresAt))];

        var site = NewSite();
        site.Answer = (request, _) => Task.FromResult(ScriptedSite.PageOf(request.Url) with
        {
            Screenshot = links[0],
            Actions = new ActionOutputs { Pdfs = [links[1]] }
        });

        var job = await Starter.StartBatchAsync(Batch(site.Url("/a")), CallerOf(key), key: null, Ct);
        await WaitForEndAsync(job.Id);

        return (job.Id, tokens);
    }

    private async Task<string> SaveAsync(DateTimeOffset expiresAt)
    {
        await using var session = NewSession();
        using var content = new MemoryStream(Encoding.UTF8.GetBytes(Job.Text));
        var token = await Blobs.SaveAsync(session, content, "image/png", expiresAt, Ct);
        await session.SaveChangesAsync(Ct);

        return token;
    }

    private async Task<int> CountAsync(string[] tokens)
    {
        var count = 0;

        foreach (var token in tokens)
        {
            await using var blob = await Blobs.OpenAsync(token, Ct);
            if (blob is not null) count++;
        }

        return count;
    }
}
