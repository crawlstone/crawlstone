using Crawlstone.Tests.Conventions.Support;
using Crawlstone.Tests.Testing.Conventions;

namespace Crawlstone.Tests.Conventions;

public class DeferredFocusConventionTests : UnitTestBase
{
    [Fact]
    public void Every_Component_With_A_Deferred_Focus_Counts_Its_Renders()
    {
        // Act
        var violations = DeferredFocuses.Uncounted().ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
        DeferredFocuses.Components.Should().NotBeEmpty();
    }

    [Theory]
    [InlineData("private readonly DeferredFocus _focus = new();", new[] { "_focus.RenderBegins", "_focus.RenderShown" })]
    [InlineData("DeferredFocus _focus = new();\n_focus.RenderBegins();", new[] { "_focus.RenderShown" })]
    [InlineData("DeferredFocus _focus = new();\nShown.RenderShown(); _focus.RenderShown();",
        new[] { "_focus.RenderBegins" })]
    [InlineData("DeferredFocus _focus = new();\n@* _focus.RenderBegins(); *@\n_focus.RenderShown();",
        new[] { "_focus.RenderBegins" })]
    [InlineData("DeferredFocus _focus = new();\n_focus.RenderBegins(); _focus.RenderShown();", new string[0])]
    public void Given_A_Deferred_Focus_The_Calls_It_Lacks_Are_Found(string code, string[] missing)
    {
        // Act
        var found = DeferredFocuses.MissingIn(code);

        // Assert
        found.Should().Equal(missing);
    }
}
