using Crawlstone.Dashboard.Formats;
using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Ui.Foundations.Indicators;

namespace Crawlstone.Tests.Common.Formats;

public class KindLooksTests
{
    [Fact]
    public void Every_Kind_Has_A_Color_Of_Its_Own_Or_That_Of_A_Scrape()
    {
        // Act
        var plain = Enum.GetValues<RequestKind>().Where(kind => kind.Hue is Hue.Neutral);

        // Assert
        plain.Should().BeEmpty();
    }

    [Fact]
    public void A_Job_Is_Called_As_The_Request_That_Started_It()
    {
        // Act
        var kinds = Enum.GetValues<JobKind>();

        // Assert
        kinds.Should().AllSatisfy(kind => kind.Request.Label.Should().Be(kind.Label));
    }
}
