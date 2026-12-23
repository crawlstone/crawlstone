using System.Globalization;
using Crawlstone.Components.Ui.DataDisplay;
using Crawlstone.Tests.Components.Ui.DataDisplay.Support;

namespace Crawlstone.Tests.Components.Ui.DataDisplay;

public class RelativeTimeTests : DataDisplayTestBase
{
    [Theory]
    [InlineData(0, "just now")]
    [InlineData(59, "just now")]
    [InlineData(60, "1 min ago")]
    [InlineData(89, "1 min ago")]
    [InlineData(90, "2 min ago")]
    [InlineData(59 * 60 + 29, "59 min ago")]
    [InlineData(59 * 60 + 30, "1 h ago")]
    [InlineData(89 * 60 + 59, "1 h ago")]
    [InlineData(90 * 60, "2 h ago")]
    [InlineData(23 * 60 * 60 + 29 * 60, "23 h ago")]
    [InlineData(23 * 60 * 60 + 30 * 60, "1 d ago")]
    [InlineData(36 * 60 * 60 - 1, "1 d ago")]
    [InlineData(36 * 60 * 60, "2 d ago")]
    [InlineData(29 * 24 * 60 * 60, "29 d ago")]
    public void Given_A_Past_Moment_It_Says_The_Nearest_Whole_Unit_Ago(int secondsAgo, string expected)
    {
        // Act
        var cut = RenderAt(DataDisplay.Now.AddSeconds(-secondsAgo));

        // Assert
        cut.Find("time").TextContent.Should().Be(expected);
    }

    [Theory]
    [InlineData(30, "just now")]
    [InlineData(5 * 60, "in 5 min")]
    [InlineData(3 * 60 * 60 - 1, "in 3 h")]
    [InlineData(3 * 60 * 60, "in 3 h")]
    [InlineData(2 * 24 * 60 * 60, "in 2 d")]
    public void Given_A_Future_Moment_It_Says_The_Nearest_Whole_Unit_Ahead(int secondsAhead, string expected)
    {
        // Act
        var cut = RenderAt(DataDisplay.Now.AddSeconds(secondsAhead));

        // Assert
        cut.Find("time").TextContent.Should().Be(expected);
    }

    [Theory]
    [InlineData(-30)]
    [InlineData(45)]
    public void Given_A_Moment_A_Month_Away_Or_More_It_Shows_Its_Local_Date(int days)
    {
        // Arrange
        var at = DataDisplay.Now.AddDays(days);
        var local = at.ToOffset(DataDisplay.LocalZone.BaseUtcOffset);
        var expected = local.ToString("d MMM yyyy", CultureInfo.CurrentCulture);

        // Act
        var cut = RenderAt(at);

        // Assert
        cut.Find("time").TextContent.Should().Be(expected);
    }

    [Fact]
    public void Gives_The_Exact_Local_Time_On_Hover()
    {
        // Arrange
        var at = DataDisplay.Now.AddHours(-3);
        var local = at.ToOffset(DataDisplay.LocalZone.BaseUtcOffset);
        var expected = local.ToString("d MMM yyyy, HH:mm", CultureInfo.CurrentCulture);

        // Act
        var cut = RenderAt(at);

        // Assert
        cut.Find("time").GetAttribute("title").Should().Be(expected);
    }

    [Fact]
    public void Gives_The_Moment_In_Utc_As_Its_Machine_Readable_Time()
    {
        // Act
        var cut = RenderAt(DataDisplay.Now);
        var machine = cut.Find("time").GetAttribute("datetime");

        // Assert
        machine.Should().MatchRegex("^[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}Z$");
        DateTimeOffset.Parse(machine!, CultureInfo.InvariantCulture).Should().Be(DataDisplay.Now);
    }

    [Fact]
    public async Task Given_A_Minute_Passes_It_Rereads_The_Clock()
    {
        // Arrange
        var cut = RenderAt(DataDisplay.Now);

        // Act
        Time.Advance(DataDisplay.RefreshEvery);
        await cut.WaitForStateAsync(() => cut.Find("time").TextContent != "just now", Timeouts.Render);

        // Assert
        cut.Find("time").TextContent.Should().Be("1 min ago");
    }

    [Fact]
    public void Given_A_Class_It_Lands_On_The_Time_Element()
    {
        // Act
        var cut = Render<RelativeTime>(parameters => parameters
            .Add(time => time.At, DataDisplay.Now)
            .Add(time => time.Class, "event-time"));

        // Assert
        cut.Find("time").ClassList.Should().Equal("relative-time", "event-time");
    }

    private IRenderedComponent<RelativeTime> RenderAt(DateTimeOffset at) =>
        Render<RelativeTime>(parameters => parameters.Add(time => time.At, at));

    [Fact]
    public void Given_The_Browser_Zone_The_Exact_Time_Reads_In_It()
    {
        // Arrange
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");
        var at = new DateTimeOffset(2026, 3, 4, 10, 0, 0, TimeSpan.Zero);

        // Act
        var cut = Render<RelativeTime>(time => time
            .Add(shown => shown.At, at)
            .AddCascadingValue(zone));

        // Assert
        cut.Find("time").GetAttribute("title").Should().Be("4 Mar 2026, 15:30");
    }
}
