using Crawlstone.Engine.Map.Relevance;
using Crawlstone.Engine.Map.Results;

namespace Crawlstone.Engine.Tests.Map.Relevance;

public class LinkRankingTests : UnitTestBase
{
    [Fact]
    public void Given_A_Phrase_The_Title_Counts_Before_The_Path_And_Both_Before_Single_Words()
    {
        // Arrange
        IReadOnlyList<MapLink> links =
        [
            Link("/nothing"),
            Link("/tirol", description: "Zirben und Holz"),
            Link("/holz"),
            Link("/shop/holz-aus-tirol.html"),
            Link("/x", title: "Unser Holz aus Tirol!")
        ];

        // Act
        var ranked = LinkRanking.Rank(links, "holz AUS tirol", Ct);

        // Assert
        PathsOf(ranked).Should().Equal("/x", "/shop/holz-aus-tirol.html", "/tirol", "/holz", "/nothing");
    }

    [Theory]
    [InlineData("offnungszeiten")]
    [InlineData("Öffnungszeiten")]
    [InlineData("O\u0308FFNUNGSZEITEN")]
    public void Given_Accents_Or_Capitals_They_Make_No_Difference(string search)
    {
        // Arrange
        IReadOnlyList<MapLink> links = [Link("/a"), Link("/%C3%B6ffnungszeiten")];

        // Act
        var ranked = LinkRanking.Rank(links, search, Ct);

        // Assert
        PathsOf(ranked).Should().Equal("/%C3%B6ffnungszeiten", "/a");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ?! ")]
    [InlineData("nowhere")]
    [InlineData("\ufffe")]
    public void Given_A_Search_Nothing_Fits_The_Order_Stays(string search)
    {
        // Arrange
        IReadOnlyList<MapLink> links = [Link("/b"), Link("/a"), Link("/c", title: "Half \ud800 a character, \ufffe none")];

        // Act
        var ranked = LinkRanking.Rank(links, search, Ct);

        // Assert
        PathsOf(ranked).Should().Equal("/b", "/a", "/c");
    }

    private static MapLink Link(string path, string? title = null, string? description = null) =>
        new(new Uri($"https://a.example{path}"), title, description, null);

    private static IEnumerable<string> PathsOf(IReadOnlyList<MapLink> links) =>
        links.Select(link => link.Url.AbsolutePath);
}
