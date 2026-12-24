using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Fetching.Http;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Features.Fetching.Http;

public class RetryAfterTests : UnitTestBase
{
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 11, 2, 8, 0, 0, TimeSpan.Zero));

    [Theory]
    [InlineData("7", 7)]
    [InlineData("0", 0)]
    [InlineData("Mon, 02 Nov 2026 08:00:30 GMT", 30)]
    [InlineData("Mon, 02 Nov 2026 07:00:00 GMT", 0)]
    public void Given_A_Wait_In_Seconds_Or_As_A_Date_It_Is_Read(string value, int seconds)
    {
        // Act
        var wait = Read(value);

        // Assert
        wait.Should().Be(TimeSpan.FromSeconds(seconds));
    }

    [Theory]
    [InlineData("")]
    [InlineData("-5")]
    [InlineData("soon")]
    public void Given_Something_Else_There_Is_No_Wait(string value)
    {
        // Act
        var wait = Read(value);

        // Assert
        wait.Should().BeNull();
    }

    private TimeSpan? Read(string value) =>
        new RetryAfter(new NetworkClock(_time)).Read(new Dictionary<string, string>
        {
            ["Retry-After"] = value
        });
}
