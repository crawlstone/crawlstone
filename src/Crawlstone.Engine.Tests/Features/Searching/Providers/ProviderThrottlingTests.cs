using System.Globalization;
using Crawlstone.Engine.Features.Searching;
using Crawlstone.Engine.Features.Searching.Pipeline;
using Crawlstone.Engine.Features.Searching.Providers;
using Crawlstone.Engine.Tests.Features.ApiKeys.Support;
using Crawlstone.Engine.Tests.Features.Searching.Support;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Features.Searching.Providers;

// What a 429 says, and how long the provider rests for it
public class ProviderThrottlingTests : UnitTestBase
{
    private SearchingTestData Searching => Data.Of<SearchingTestData>();

    [Theory]
    [InlineData("120", 120)]
    [InlineData("2147483647", 86_400)]
    [InlineData("99999999999999999999", 5)]
    public async Task Given_Retry_After_In_Seconds_The_Provider_Rests_At_Most_A_Day(string retryAfter, int seconds)
    {
        // Arrange
        using var cooldowns = Cooldowns(out var clock);
        var failure = await ThrottledAsync(retryAfter);

        // Act
        cooldowns.Note(SearchProviderKind.Serper, failure, cooldowns.Settings);

        // Assert
        AssertRests(cooldowns, clock, TimeSpan.FromSeconds(seconds));
    }

    [Theory]
    [InlineData(10, 10)]
    [InlineData(43_200, 1_440)]
    public async Task Given_Retry_After_As_A_Date_The_Provider_Rests_Until_Then(int minutesAhead, int minutes)
    {
        // Arrange
        using var cooldowns = Cooldowns(out var clock);
        var date = clock.GetUtcNow().AddMinutes(minutesAhead).ToString("R", CultureInfo.InvariantCulture);
        var failure = await ThrottledAsync(date);

        // Act
        cooldowns.Note(SearchProviderKind.Serper, failure, cooldowns.Settings);

        // Assert
        AssertRests(cooldowns, clock, TimeSpan.FromMinutes(minutes));
    }

    private static ProviderCooldowns Cooldowns(out FakeTimeProvider clock)
    {
        clock = new(ProviderSite.Now);
        return new(new OptionsMonitorStub<SearchOptions>(new()), clock);
    }

    private static void AssertRests(ProviderCooldowns cooldowns, FakeTimeProvider clock, TimeSpan rest)
    {
        clock.Advance(rest - TimeSpan.FromSeconds(1));
        cooldowns.FindRest(SearchProviderKind.Serper).Should().NotBeNull();

        clock.Advance(TimeSpan.FromSeconds(1));
        cooldowns.FindRest(SearchProviderKind.Serper).Should().BeNull();
    }

    private async Task<SearchProviderException> ThrottledAsync(string retryAfter)
    {
        await using var site = await ProviderSite.StartAsync(Searching.Key);
        site.Loopback.Answer("/serper/search", context =>
        {
            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            context.Response.Headers.RetryAfter = retryAfter;
            return Task.CompletedTask;
        });

        var search = () => site.Serper.SearchAsync(ProviderQueries.Of(Searching.Query), Ct);

        return await Assert.ThrowsAsync<SearchProviderException>(search);
    }
}
