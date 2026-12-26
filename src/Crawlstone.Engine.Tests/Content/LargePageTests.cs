using System.Text;
using System.Text.RegularExpressions;
using Crawlstone.Engine.Content.Options;
using Crawlstone.Engine.Content.Results;
using Crawlstone.Engine.Tests.Content.Support;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Engine.Tests.Content;

// The limits against hostile pages take nothing from a large one: every marked piece of it is in the Markdown
public partial class LargePageTests : UnitTestBase
{
    [Fact]
    public async Task Given_A_Reference_Manual_Of_Five_Megabytes_It_Is_Read_Whole()
    {
        // Arrange
        const int sections = 1_800;
        var manual = string.Concat(Enumerable.Range(0, sections).Select(SectionOf));

        // Act
        var content = await ReadAsync($"<title>Manual</title><main>{manual}</main>");

        // Assert
        manual.Length.Should().BeGreaterThan(5_000_000);
        MarksIn(content).Should().Be(22 * sections);
        content.Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Table_Of_Five_Thousand_Rows_It_Stays_A_Table()
    {
        // Arrange
        const int rows = 5_000;
        var body = string.Concat(Enumerable.Range(0, rows).Select(RowOf));

        // Act
        var content = await ReadAsync(
            "<main><table><tr><th>Group<th>Part<th>Price<th>Stock<th>Weight<th>Note</tr>"
            + $"{body}<tr><td colspan=100>the end</td></tr></table></main>");

        // Assert
        MarksIn(content).Should().Be(2 * rows);
        content.Markdown!.Split('\n').Count(line => line.StartsWith("| group ")).Should().Be(rows);
        content.Markdown.Should().Contain("| group 999 | [part m9998x](https://docs.example.test/part/4999) |");
        content.Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_An_Index_Of_Twenty_Thousand_Links_Each_Is_Kept()
    {
        // Arrange
        const int links = 20_000;
        var index = string.Concat(Enumerable.Range(0, links).Select(LinkOf));

        // Act
        var content = await ReadAsync($"<main><h1>Index</h1><ul>{index}</ul></main>");

        // Assert
        MarksIn(content).Should().Be(links);
        content.Links.Should().HaveCount(links);
        content.DiscoveredLinks.Should().HaveCount(links);
        content.Warnings.Should().BeEmpty();
    }

    // Prose, a list and highlighted code, whose spans make most of the elements
    private static string SectionOf(int number)
    {
        var first = 22 * number;
        var section = new StringBuilder($"<section id=s{number}><h2>Section m{first}x</h2>");

        for (var mark = first + 1; mark < first + 22; mark++)
        {
            section.Append((mark % 3) switch
            {
                0 => $"<p>The <code>valve</code> of the <a href=/valve/{mark}>pump</a> opens at m{mark}x bar.</p>\n",
                1 => $"<ul><li>A pump lifts the water of the well up to {Prose}, m{mark}x.</li></ul>\n",
                _ => $"<pre class=language-c><code><span class=k>var</span> <span class=n>m{mark}x</span> "
                    + "<span class=o>=</span> <span class=n>open</span><span class=p>(</span>"
                    + "<span class=s>\"valve\"</span><span class=p>);</span>\n</code></pre>\n"
            });
        }

        return section.Append("</section>").ToString();
    }

    private static string RowOf(int row) =>
        (row % 5 == 0 ? $"<tr><td rowspan=5>group {row / 5}</td>" : "<tr>")
        + $"<td><a href=/part/{row}>part m{2 * row}x</a></td><td>{row}.00</td><td>{row % 7}</td><td>{row % 90} kg</td>"
        + $"<td>note m{2 * row + 1}x</td></tr>\n";

    private static string LinkOf(int number) =>
        $"<li><a href=\"/entries/2026/{number}/a-pump-for-the-well?ref=index\">Entry m{number}x</a></li>\n";

    private const string Prose = "the tank above the house, which holds enough for a week";

    private static int MarksIn(PageContent content) =>
        Mark()
            .Matches(content.Markdown!)
            .Select(match => match.Value)
            .Distinct()
            .Count();

    [GeneratedRegex("m[0-9]+x")]
    private static partial Regex Mark();

    private static Task<PageContent> ReadAsync(string html) =>
        ContentReaders.New(new FakeTimeProvider())
            .ReadAsync(ContentSources.Html(html), new ContentOptions(), ContentSources.CleanedParts, Ct);
}
