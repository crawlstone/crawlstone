using Firecrawl.Exceptions;
using Firecrawl.Models;
using Flint.Tests.Contract.Support;
using Flint.Tests.Testing.Site;

namespace Flint.Tests.Contract;

// The SDK repeats a 408 and every 5xx, and each attempt is a whole scrape
public class ErrorContractTests(ContractFixture fixture) : ContractTestBase(fixture)
{
    private const string PrivateAddress = "http://169.254.169.254/latest/meta-data/";

    [Fact]
    public async Task Given_A_Key_Of_Firecrawl_The_Sdk_Says_It_Is_Not_Valid()
    {
        // Arrange
        var client = ClientWith("fc-0123456789abcdef0123456789abcdef");

        // Act
        var failure = await Record.ExceptionAsync(() => client.ScrapeAsync(PrivateAddress, cancellationToken: Ct));

        // Assert
        failure.Assert.Failed<AuthenticationException>(401, "UNAUTHORIZED");
        Calls.Attempts.Should().Be(1);
    }

    [Fact]
    public async Task Given_A_Private_Address_The_Sdk_Throws_Once()
    {
        // Arrange
        var client = await ClientAsync();

        // Act
        var failure = await Record.ExceptionAsync(() => client.ScrapeAsync(PrivateAddress, cancellationToken: Ct));

        // Assert
        failure.Assert.Failed<FirecrawlException>(400, "BLOCKED_ADDRESS");
        Calls.Attempts.Should().Be(1);
    }

    [Fact]
    public async Task Given_A_Format_Flint_Does_Not_Build_The_Message_Names_It()
    {
        // Arrange
        var site = Site();
        var client = await ClientAsync();
        var options = new ScrapeOptions
        {
            Formats = ["branding"]
        };

        // Act
        var failure = await Record.ExceptionAsync(() => client.ScrapeAsync(site.Url("/").AbsoluteUri, options, Ct));

        // Assert
        failure.Assert.Failed<FirecrawlException>(400, "INVALID_REQUEST");
        failure!.Message.Should().Contain("`branding`");
        Calls.Attempts.Should().Be(1);
    }

    [Fact]
    public async Task Given_A_Site_That_Cannot_Be_Reached_The_Sdk_Does_Not_Repeat_The_Fetch()
    {
        // Arrange
        var site = Site();
        var client = await ClientAsync();

        // Act
        var failure = await Record.ExceptionAsync(
            () => client.ScrapeAsync(site.SecureUrl("/").AbsoluteUri, cancellationToken: Ct));

        // Assert
        failure.Assert.Failed<FirecrawlException>(422, "TLS_FAILED");
        Calls.Attempts.Should().Be(1);
    }

    [Fact]
    public async Task Given_Too_Many_Requests_The_Sdk_Says_So_And_Does_Not_Try_Again()
    {
        // Arrange
        var client = await ClientAsync(requestsPerMinute: 1);
        await client.GetCreditUsageAsync(Ct);

        // Act
        var failure = await Record.ExceptionAsync(() => client.GetCreditUsageAsync(Ct));

        // Assert
        failure.Assert.Failed<RateLimitException>(429, "RATE_LIMITED");
        Calls.Attempts.Should().Be(2);
    }

    [Fact]
    public async Task Given_A_Page_That_Takes_Too_Long_The_Sdk_Tries_Again_And_Throws()
    {
        // Arrange
        var never = new TaskCompletionSource();
        var site = Fixture.Site.NewHost().Answer("/", SiteAnswers.Stalled(never.Task));
        var client = await ClientAsync();
        var options = new ScrapeOptions
        {
            Timeout = 1_000
        };

        // Act
        var failure = await Record.ExceptionAsync(() => client.ScrapeAsync(site.Url("/").AbsoluteUri, options, Ct));

        // Assert
        failure.Assert.Failed<FirecrawlException>(408, "SCRAPE_TIMEOUT");
        Calls.Attempts.Should().Be(2);
    }

    [Fact]
    public async Task Given_A_Form_Sent_Before_The_Time_Was_Up_The_Sdk_Does_Not_Send_It_Again()
    {
        // Arrange
        var site = Fixture.Site.NewHost()
            .Answer("/", SiteAnswers.Html(FormPage.Html))
            .Answer("/order", SiteAnswers.Html(FormPage.Sent));
        await StartChromeAsync();
        var client = await ClientAsync();
        var options = new ScrapeOptions
        {
            Timeout = 6_000,
            Actions =
            [
                new() { ["type"] = "click", ["selector"] = "#send" },
                new() { ["type"] = "wait", ["milliseconds"] = 30_000 }
            ]
        };

        var before = Calls.Attempts;

        // Act
        var failure = await Record.ExceptionAsync(() => client.ScrapeAsync(site.Url("/").AbsoluteUri, options, Ct));

        // Assert
        site.Forms.Should().Be(1);
        Calls.Attempts.Should().Be(before + 1);
        failure.Assert.Failed<FirecrawlException>(422, "UNPROCESSABLE");
        failure!.Message.Should().Contain("1 of 2 actions had run.");
    }

    // Its start would count against the time of the first scrape that needs it, and take most of it on a busy machine
    private async Task StartChromeAsync()
    {
        var client = await ClientAsync(keyName: "warm-up");
        var options = new ScrapeOptions { Actions = [new() { ["type"] = "wait", ["milliseconds"] = 1 }] };
        await client.ScrapeAsync(Site().Url("/").AbsoluteUri, options, Ct);
    }
}
