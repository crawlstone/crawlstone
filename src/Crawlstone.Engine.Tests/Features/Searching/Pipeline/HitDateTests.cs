using Crawlstone.Engine.Features.Searching.Pipeline;

namespace Crawlstone.Engine.Tests.Features.Searching.Pipeline;

public class HitDateTests : UnitTestBase
{
    [Theory]
    [InlineData("2026-12-11T20:29:00", "2026-12-11T20:29:00")]
    [InlineData("2026-12-11T20:29:00Z", "2026-12-11T20:29:00Z")]
    [InlineData("Dec 11, 2026", "2026-12-11T00:00:00")]
    [InlineData("11 December 2026", "2026-12-11T00:00:00")]
    [InlineData("11/17/2026", "2026-11-17T00:00:00")]
    [InlineData("20/03/2024", "2024-03-20T00:00:00")]
    [InlineData("05/05/2026", "2026-05-05T00:00:00")]
    [InlineData("1.12.2026", "2026-12-01T00:00:00")]
    [InlineData("9/1/2025", "9/1/2025")]
    [InlineData("20/12/2569", "20/12/2569")]
    [InlineData("31/02/2026", "31/02/2026")]
    [InlineData("May 2026", "May 2026")]
    [InlineData("12/2026", "12/2026")]
    [InlineData("3 mai 2026", "3 mai 2026")]
    [InlineData("3 days ago", "3 days ago")]
    [InlineData("vor 20 Stunden", "vor 20 Stunden")]
    [InlineData("Il y a 4 heures", "Il y a 4 heures")]
    [InlineData("9 時間前", "9 時間前")]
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
