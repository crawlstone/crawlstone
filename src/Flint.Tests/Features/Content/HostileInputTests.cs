using Flint.Features.Content;
using Flint.Tests.Features.Content.Support;

namespace Flint.Tests.Features.Content;

// Work on page text is linear in its size (R3-1): quadratic work on these runs into the reader's own 30 s
public class HostileInputTests : UnitTestBase
{
    private const ContentNeeds Everything =
        ContentNeeds.Markdown | ContentNeeds.Html | ContentNeeds.Links | ContentNeeds.Images;

    [Theory]
    [InlineData("", "<!--x-->", 100_000)]
    [InlineData("", "<p>words</p>", 100_000)]
    [InlineData("<div>", "<span>w </span>", 100_000)]
    [InlineData("<h2>", "w<br>", 100_000)]
    [InlineData("<details>", "<i></i> x", 100_000)]
    [InlineData("<dl><dt>", "<i>w</i> ", 100_000)]
    [InlineData("<a href=/a>", "<p>w</p>", 100_000)]
    [InlineData("<ul>", "<li>w</li>", 100_000)]
    [InlineData("<table><tr><td>", "<p>w</p>", 100_000)]
    [InlineData("<table>", "<tr><td>a</td><td>b</td></tr>", 40_000)]
    [InlineData("<pre>", "<span>w</span>\n", 100_000)]
    [InlineData("", "<b>w</b>", 100_000)]
    [InlineData("", "<img src=a.png>", 100_000)]
    [InlineData("", "<noscript>x</noscript>", 50_000)]
    [InlineData("<noscript>", "<", 5_000_000)]
    [InlineData("", "<video src=a></video>", 50_000)]
    [InlineData("<p>", "*_`[<a ", 100_000)]
    [InlineData("", "<div>", 100_000)]
    public async Task Given_A_Huge_Run_Of_One_Thing_It_Is_Read_In_Time(string start, string unit, int count)
    {
        // Arrange
        var html = start + string.Concat(Enumerable.Repeat(unit, count));
        var reader = new ContentReader(new ContentLimitsStub(), TimeProvider.System);

        // Act
        var content = await reader.ReadAsync(ContentSources.Html(html), new ContentOptions(), Everything, Ct);

        // Assert
        content.Markdown.Should().NotBeNull();
    }

    [Theory]
    [InlineData("<pre>a</pre>")]
    [InlineData("<p hidden>a</p>")]
    [InlineData("<a></a>")]
    [InlineData("<img>")]
    public async Task Given_A_Huge_Attribute_Above_Many_Elements_It_Is_Read_In_Time(string unit)
    {
        // Arrange
        var classes = string.Concat(Enumerable.Repeat("x ", 500_000));
        var html = $"<div class=\"{classes}\">" + string.Concat(Enumerable.Repeat(unit, 50_000));
        var reader = new ContentReader(new ContentLimitsStub(), TimeProvider.System);

        // Act
        var content = await reader.ReadAsync(ContentSources.Html(html), new ContentOptions(), Everything, Ct);

        // Assert
        content.Markdown.Should().NotBeNull();
    }

    [Theory]
    [InlineData("<pre>a</pre>")]
    [InlineData("<a></a>")]
    [InlineData("<img>")]
    [InlineData("<button>a</button>")]
    public async Task Given_Many_Elements_At_The_Deepest_Level_They_Are_Read_In_Time(string unit)
    {
        // Arrange
        var html = string.Concat(Enumerable.Repeat("<div>", 500)) + string.Concat(Enumerable.Repeat(unit, 100_000));
        var reader = new ContentReader(new ContentLimitsStub(), TimeProvider.System);

        // Act
        var content = await reader.ReadAsync(ContentSources.Html(html), new ContentOptions(), Everything, Ct);

        // Assert
        content.Markdown.Should().NotBeNull();
    }

    [Theory]
    [InlineData("<pre>a</pre>")]
    [InlineData("<p hidden>a</p>")]
    public async Task Given_An_Element_Of_Countless_Attributes_It_Is_Read_In_Time(string unit)
    {
        // Arrange
        var attributes = string.Join(' ', Enumerable.Range(0, 200_000).Select(number => "a" + number));
        var html = $"<div {attributes}>" + string.Concat(Enumerable.Repeat(unit, 50_000));
        var reader = new ContentReader(new ContentLimitsStub(), TimeProvider.System);

        // Act
        var content = await reader.ReadAsync(ContentSources.Html(html), new ContentOptions(), Everything, Ct);

        // Assert
        content.Markdown.Should().NotBeNull();
    }
}
