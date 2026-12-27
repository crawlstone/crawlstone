using Crawlstone.Ui.DataDisplay.Code;

namespace Crawlstone.Ui.Tests.DataDisplay.Code;

public class CodeHighlighterTests
{
    [Theory]
    [InlineData(CodeSyntax.Json, """{"title": "A \"b\"", "n": -1.5, "ok": true}""", "name", "\"title\"")]
    [InlineData(CodeSyntax.Json, """{"title": "A \"b\"", "n": -1.5, "ok": true}""", "text", "\"A \\\"b\\\"\"")]
    [InlineData(CodeSyntax.Json, """{"title": "A \"b\"", "n": -1.5, "ok": true}""", "keyword", "true")]
    [InlineData(CodeSyntax.Shell, "curl -X POST \"$KEY\"", "keyword", "curl")]
    [InlineData(CodeSyntax.Shell, "curl -X POST \"$KEY\"", "number", "-X")]
    [InlineData(CodeSyntax.CSharp, "var key = \"a\"; // why", "keyword", "var")]
    [InlineData(CodeSyntax.CSharp, "var key = \"a\"; // why", "comment", "// why")]
    [InlineData(CodeSyntax.Shell, "-d 'don'\\''t' -X", "text", "'t'")]
    [InlineData(CodeSyntax.Shell, "curl -d '{\"url\": 1}'", "name", "\"url\"")]
    [InlineData(CodeSyntax.Html, "<!-- a ---><p>", "comment", "<!-- a --->")]
    [InlineData(CodeSyntax.Html, "<!-- a --><a href=\"/x\">y</a>", "comment", "<!-- a -->")]
    [InlineData(CodeSyntax.Html, "<!-- a --><a href=\"/x\">y</a>", "name", "href")]
    [InlineData(CodeSyntax.Html, "<!-- a --><a href=\"/x\">y</a>", "tag", "</a")]
    [InlineData(CodeSyntax.Markdown, "# Title\n[text](https://a.example)", "tag", "# Title")]
    [InlineData(CodeSyntax.Markdown, "# Title\n[text](https://a.example)", "name", "https://a.example")]
    public void Given_A_Language_It_Names_The_Kind_Of_A_Piece(CodeSyntax syntax, string code, string kind, string text)
    {
        // Act
        var tokens = CodeHighlighter.TokensOf(code, syntax);

        // Assert
        tokens.Should().Contain(new CodeToken(kind, text));
        string.Concat(tokens.Select(token => token.Text)).Should().Be(code);
    }

    [Theory]
    [InlineData(CodeSyntax.Shell)]
    [InlineData(CodeSyntax.CSharp)]
    [InlineData(CodeSyntax.Json)]
    [InlineData(CodeSyntax.Html)]
    [InlineData(CodeSyntax.Markdown)]
    public void Given_Broken_Code_Of_A_Strangers_Page_It_Keeps_Every_Letter(CodeSyntax syntax)
    {
        // Arrange
        var code = string.Concat(Enumerable.Repeat("<!-- \"[ \\ `** </ $ {'\n#", CodeHighlighter.MaxColored / 10));

        // Act
        var tokens = CodeHighlighter.TokensOf(code, syntax);

        // Assert
        string.Concat(tokens.Select(token => token.Text)).Should().Be(code);
    }

    [Fact]
    public void Given_A_Piece_Over_Several_Lines_Each_Line_Has_Its_Part()
    {
        // Act
        var lines = CodeHighlighter.LinesOf("<!-- a\n\nb --><p>", CodeSyntax.Html);

        // Assert
        lines.Should().HaveCount(3);
        lines[0].Should().Equal(new CodeToken("comment", "<!-- a"));
        lines[1].Should().BeEmpty();
        lines[2][0].Should().Be(new CodeToken("comment", "b -->"));
    }
}
