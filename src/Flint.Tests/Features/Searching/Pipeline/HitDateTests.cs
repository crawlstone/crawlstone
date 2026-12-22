using Flint.Features.Searching.Pipeline;

namespace Flint.Tests.Features.Searching.Pipeline;

public class HitDateTests : UnitTestBase
{
    [Theory]
    [InlineData("2026-12-11T20:29:00", "2026-12-11T20:29:00")]
    [InlineData("2026-12-11T20:29:00Z", "2026-12-11T20:29:00Z")]
    [InlineData("Dec 11, 2026", "2026-12-11T00:00:00")]
    [InlineData("3 days ago", "3 days ago")]
    [InlineData("May", "May")]
    [InlineData(null, null)]
    public void Given_A_Date_It_Is_Iso_Where_It_Reads_As_One(string? date, string? expected)
    {
        // Act
        var written = HitDate.Of(date);

        // Assert
        written.Should().Be(expected);
    }
}
