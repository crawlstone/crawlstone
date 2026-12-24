using Crawlstone.Engine.Tests.Testing.Site;
using Crawlstone.Engine.Tests.Contract.Support;

namespace Crawlstone.Engine.Tests.Contract;

public class AccountContractTests(ContractFixture fixture) : ContractTestBase(fixture)
{
    [Fact]
    public async Task Credits_Are_Always_Left()
    {
        // Arrange
        var client = await ClientAsync();

        // Act
        var usage = await client.GetCreditUsageAsync(Ct);

        // Assert
        usage.TotalCreditsUsed.Should().Be(0);
        usage.RemainingCredits.Should().Be(1_000_000_000);
    }

    [Fact]
    public async Task Concurrency_Is_That_Of_Crawlstone()
    {
        // Arrange
        var client = await ClientAsync();

        var gate = new TaskCompletionSource();
        var arrived = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var held = SiteAnswers.Held(gate.Task, SiteAnswers.Html(Scraping.Page));
        var site = Fixture.Site.NewHost().Answer("/", context =>
        {
            arrived.TrySetResult();
            return held(context);
        });
        var scrape = client.ScrapeAsync(site.Url("/").AbsoluteUri, cancellationToken: Ct);
        await arrived.Task.WaitAsync(Ct);

        // Act
        var concurrency = await client.GetConcurrencyAsync(Ct);

        // Assert
        concurrency.Current.Should().Be(1);
        concurrency.MaxConcurrency.Should().Be(16);

        gate.SetResult();
        await scrape;
    }
}
