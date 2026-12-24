using System.Globalization;
using Crawlstone.Engine.Features.Fetching;
using Crawlstone.Engine.Features.Mapping.Sitemaps;

namespace Crawlstone.Engine.Tests.Features.Mapping.Sitemaps;

public class SitemapReadingTests : UnitTestBase
{
    // Where a reading without a limit is stopped, before it has taken much memory
    private const int TooMany = 2 * SitemapReading.MostFiles;

    private static readonly SitemapOwner Owner = new(new Uri("https://a.example/"), new RequestOptions());

    [Fact]
    public void Given_Indexes_That_Name_Files_Without_End_Those_Read_And_Those_Waiting_Are_Few()
    {
        // Arrange
        var read = 0;
        var mostKnown = 0;
        var reading = NewReading();

        // Act
        reading.Start([new Uri("https://a.example/sitemap.xml")], areNamed: true);

        while (read < TooMany && reading.TakeFile() is not null)
        {
            read++;
            reading.Add(new SitemapFile([], FilesOf(read), IsWhole: true), Ct);
            mostKnown = Math.Max(mostKnown, read + reading.WaitingFiles);
        }

        // Assert
        read.Should().Be(SitemapReading.MostFiles);
        mostKnown.Should().Be(SitemapReading.MostFiles);
        reading.HasGaps.Should().BeTrue();
    }

    [Fact]
    public void Given_An_Index_That_Names_Itself_It_Is_Read_Once()
    {
        // Arrange
        var index = new Uri("https://a.example/sitemap.xml");
        var reading = NewReading();
        reading.Start([index, index], areNamed: true);

        // Act
        var first = reading.TakeFile();
        reading.Add(new SitemapFile([], [index], IsWhole: true), Ct);
        var second = reading.TakeFile();

        // Assert
        first.Should().Be(index);
        second.Should().BeNull();
        reading.HasGaps.Should().BeFalse();
    }

    [Fact]
    public void Given_An_Index_In_Too_Many_Others_Its_Files_Are_Left_Alone()
    {
        // Arrange
        var reading = NewReading();
        var read = new List<Uri>();
        reading.Start([new Uri("https://a.example/0")], areNamed: true);

        // Act
        while (reading.TakeFile() is { } file)
        {
            read.Add(file);
            var next = new Uri(file, read.Count.ToString(CultureInfo.InvariantCulture));
            reading.Add(new SitemapFile([], [next], IsWhole: true), Ct);
        }

        // Assert
        read.Should().HaveCount(4);
        read[^1].AbsolutePath.Should().Be("/3");
        reading.HasGaps.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Crawl_That_Is_Cancelled_The_Pages_Of_A_File_Are_Not_All_Looked_At()
    {
        // Arrange
        using var stopping = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        await stopping.CancelAsync();
        var reading = NewReading();

        // Act
        var add = () => reading.Add(new SitemapFile([new ListedPage(new Uri("https://a.example/1"), null)], [], IsWhole: true), stopping.Token);

        // Assert
        add.Should().Throw<OperationCanceledException>();
        reading.IsEmpty.Should().BeTrue();
    }

    private static SitemapReading NewReading() =>
        new(Owner, pages => pages.Select(page => new SitemapPage(page.Url, page.Url.AbsoluteUri, null)), most: 10)
        {
            Enter = (_, _) => throw new InvalidOperationException("This reading asks no site.")
        };

    [Fact]
    public void Given_Files_That_Took_The_Time_Of_A_Reading_No_Other_Is_Read()
    {
        // Arrange
        var reading = NewReading();
        reading.Start([new Uri("https://a.example/1"), new Uri("https://a.example/2")], areNamed: true);

        // Act
        var first = reading.TakeFile();
        reading.Spend(reading.TimeLeft);
        var second = reading.TakeFile();

        // Assert
        first.Should().NotBeNull();
        second.Should().BeNull();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Given_Something_Else_In_Place_Of_A_Sitemap_It_Is_Missed_Only_Where_One_Was_Named(bool isNamed)
    {
        // Arrange
        var reading = NewReading();
        reading.Start([new Uri("https://a.example/sitemap.xml")], isNamed);
        reading.TakeFile();

        // Act
        reading.Add(new SitemapFile([], [], IsWhole: false), Ct);

        // Assert
        reading.HasGaps.Should().Be(isNamed);
    }

    private static List<Uri> FilesOf(int index) =>
    [
        .. Enumerable
            .Range(1, 300)
            .Select(number => new Uri($"https://a.example/{index}/{number}"))
    ];
}
