using Crawlstone.Engine.Features.Jobs;
using Crawlstone.Features.Jobs.Pages;
using Crawlstone.Tests.Features.Jobs.Pages.Support;

namespace Crawlstone.Tests.Features.Jobs.Pages;

public class ProgressWordsTests : UnitTestBase
{
    [Fact]
    public void Given_A_Running_Batch_It_Says_How_Many_Are_Done_And_To_Go()
    {
        // Arrange
        var job = JobDetailsFake.Running(JobKind.Batch) with { Total = 128, Completed = 74, Failed = 3 };

        // Act
        var said = ProgressWords.Of(job);

        // Assert
        said.Should().Be("77 of 128 pages done, 3 of them failed. 51 to go.");
    }

    [Fact]
    public void Given_A_Running_Crawl_With_Failed_Pages_It_Counts_Them_As_Done()
    {
        // Arrange
        var job = JobDetailsFake.Running(JobKind.Crawl) with { Total = 128, Completed = 74, Failed = 3 };

        // Act
        var said = ProgressWords.Of(job);

        // Assert
        said.Should().Be(
            "77 of 128 pages found so far done, 3 of them failed. 51 to go, and the crawl may find more.");
    }

    [Fact]
    public void Given_A_Running_Crawl_It_Says_The_Total_Still_Grows()
    {
        // Arrange
        var job = JobDetailsFake.Running(JobKind.Crawl) with { Total = 10, Completed = 4, Skipped = 2 };

        // Act
        var said = ProgressWords.Of(job);

        // Assert
        said.Should().Be("4 of 10 pages found so far done. 6 to go, and the crawl may find more. 2 skipped.");
    }

    [Fact]
    public void Given_A_Job_Without_A_Done_Page_It_Says_So()
    {
        // Act
        var said = ProgressWords.Of(JobDetailsFake.Running(JobKind.Crawl) with { Total = 1 });

        // Assert
        said.Should().Be("No pages done yet. 1 found so far.");
    }

    [Fact]
    public void Given_A_Completed_Job_It_Says_How_Long_It_Took()
    {
        // Arrange
        var job = JobDetailsFake.Ended(JobStatus.Completed) with { Total = 128, Completed = 125, Failed = 3 };

        // Act
        var said = ProgressWords.Of(job);

        // Assert
        said.Should().Be("Completed in 3 min 12 s. 128 of 128 pages done, 3 of them failed.");
    }

    [Fact]
    public void Given_A_Reason_With_The_Browsers_Code_It_Is_Left_Out()
    {
        // Arrange
        var job = JobDetailsFake.Ended(JobStatus.Failed) with
        {
            Error = "The page of docs.example did not load (ERR_EMPTY_RESPONSE)."
        };

        // Act
        var said = ProgressWords.Of(job);

        // Assert
        said.Should().Be("Failed after 3 min 12 s. The page of docs.example did not load.");
    }

    [Theory]
    [InlineData("None of the URLs can be scraped.")]
    [InlineData("None of the URLs can be scraped")]
    public void Given_A_Failed_Job_It_Gives_The_Reason(string error)
    {
        // Arrange
        var job = JobDetailsFake.Ended(JobStatus.Failed) with { Error = error };

        // Act
        var said = ProgressWords.Of(job);

        // Assert
        said.Should().Be("Failed after 3 min 12 s. None of the URLs can be scraped.");
    }

    [Fact]
    public void Given_A_Cancelled_Job_It_Names_Who_And_What_Was_Fetched()
    {
        // Arrange
        var job = JobDetailsFake.Ended(JobStatus.Cancelled) with
        {
            CancelledBy = "Anna",
            Total = 128,
            Completed = 74
        };

        // Act
        var said = ProgressWords.Of(job);

        // Assert
        said.Should().Be("Cancelled by Anna after 3 min 12 s. 74 of 128 pages done.");
    }
}
