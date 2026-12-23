using System.Text.RegularExpressions;
using Crawlstone.Tests.Conventions.Support;
using Crawlstone.Tests.Testing.Conventions;

namespace Crawlstone.Tests.Conventions;

// A pointer, wheel or scroll handler of Blazor sends every move over the circuit; a script reports changes instead
public partial class PointerConventionTests : UnitTestBase
{
    [GeneratedRegex(@"@?\bon(pointermove|mousemove|wheel|scroll)\b")]
    private static partial Regex FloodingHandler { get; }

    [Fact]
    public void No_Component_Handles_A_Flooding_Event_In_Dot_Net()
    {
        // Act
        var violations = StyleSources.MarkupFiles
            .Concat(StyleSources.CodeFiles)
            .SelectMany(Violations)
            .ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
    }

    [Theory]
    [InlineData("<div @onpointermove=\"Move\">")]
    [InlineData("<div @onmousemove=\"Move\">")]
    [InlineData("<div @onwheel=\"Wheel\">")]
    [InlineData("<div @onscroll:preventDefault>")]
    [InlineData("builder.AddAttribute(1, \"onwheel\", callback);")]
    public void Given_A_Flooding_Handler_It_Is_Found(string line)
    {
        // Act
        var found = FloodingHandler.IsMatch(line);

        // Assert
        found.Should().BeTrue();
    }

    [Theory]
    [InlineData("<div @onpointerenter=\"Enter\">")]
    [InlineData("<div @onclick=\"Scroll\">")]
    public void Given_Another_Handler_Nothing_Is_Found(string line)
    {
        // Act
        var found = FloodingHandler.IsMatch(line);

        // Assert
        found.Should().BeFalse();
    }

    private static IEnumerable<string> Violations(string file)
    {
        var lines = TestSources.Lines(file);

        return lines
            .Select((line, index) => (Line: line, Number: index + 1))
            .Where(entry => FloodingHandler.IsMatch(entry.Line))
            .Select(entry => $"{file}:{entry.Number}: report the change from wwwroot/js instead, see pointer.js");
    }
}
