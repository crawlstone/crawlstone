using Crawlstone.Tests.Conventions.Support;
using Crawlstone.Tests.Testing.Conventions;

namespace Crawlstone.Tests.Conventions;

public class BindingConventionTests
{
    [Fact]
    public void No_Field_Writes_Its_Value_Beside_An_Input_Handler()
    {
        // Act
        var violations = BindingSources.UnboundTyping().ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
    }

    [Theory]
    [InlineData("""<input value="@Text" @oninput="OnInput" />""")]
    [InlineData("""<textarea @oninput="args => Set(args)" rows="2" value="@Text"></textarea>""")]
    public void Given_A_Value_And_An_Input_Handler_The_Scan_Finds_The_Field(string markup)
    {
        // Act
        var lines = Markup.UnboundTypingLines(markup).ToList();

        // Assert
        lines.Should().Equal(1);
    }

    [Theory]
    [InlineData("""<input @bind:get="Text" @bind:set="SetAsync" @bind:event="oninput" />""")]
    [InlineData("""<input value="@Text" @onchange="OnChange" />""")]
    [InlineData("""<input type="search" @oninput="OnInput" />""")]
    [InlineData("""@* <input value="@Text" @oninput="OnInput" /> *@""")]
    public void Given_A_Bound_Or_One_Way_Field_The_Scan_Passes_It(string markup)
    {
        // Act
        var lines = Markup.UnboundTypingLines(markup).ToList();

        // Assert
        lines.Should().BeEmpty();
    }
}
