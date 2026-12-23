using Crawlstone.Components.Ui.Primitives;
using Crawlstone.Tests.Components.Ui.Primitives.Support;

namespace Crawlstone.Tests.Components.Ui.Primitives;

public class ElementIdsTests : PrimitivesTestBase
{
    [Fact]
    public void Given_Two_Calls_The_Ids_Differ()
    {
        // Act
        var first = ElementIds.Next("dialog");
        var second = ElementIds.Next("dialog");

        // Assert
        second.Should().NotBe(first);
    }

    [Fact]
    public void Starts_With_The_Prefix_And_Ends_With_A_Number()
    {
        // Act
        var id = ElementIds.Next("field");

        // Assert
        id.Should().MatchRegex("^field-[0-9]+$");
    }
}
