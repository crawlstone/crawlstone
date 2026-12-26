using Crawlstone.Tests.Conventions.Support;
using Crawlstone.Tests.Testing.Conventions;

namespace Crawlstone.Tests.Conventions;

public class StyleConventionTests
{
    [Fact]
    public void Every_Stylesheet_But_The_Tokens_Holds_No_Raw_Value()
    {
        // Act
        var violations = StyleSources.InStylesheets().ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
    }

    [Fact]
    public void No_Stylesheet_Nests_A_Rule_In_A_Rule()
    {
        // Act
        var violations = StyleSources.NestedRules().ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
    }

    [Fact]
    public void Every_Style_Attribute_Holds_No_Raw_Value()
    {
        // Act
        var violations = StyleSources.InStyleAttributes().ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
    }

    [Fact]
    public void Every_Style_Built_In_Code_Holds_No_Raw_Value()
    {
        // Act
        var violations = StyleSources.InStyleStrings().ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
    }

    [Fact]
    public void Every_Svg_Paint_Attribute_Holds_No_Raw_Color()
    {
        // Act
        var violations = StyleSources.InPaintAttributes().ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
    }

    [Fact]
    public void No_Markup_Holds_A_Style_Element()
    {
        // Act
        var violations = StyleSources.StyleElements().ToList();

        // Assert
        violations.Should().BeEmpty(Listings.Of(violations));
    }

    [Fact]
    public void The_Scan_Reads_The_Stylesheets_Markup_And_Code_Of_The_App_But_Not_The_Tokens()
    {
        // Act
        var stylesheets = StyleSources.Stylesheets;
        var markup = StyleSources.MarkupFiles;
        var code = StyleSources.CodeFiles;

        // Assert
        stylesheets.Should().Contain("src/Crawlstone.Ui/Foundations/Buttons/Button.razor.css");
        stylesheets.Should().Contain("src/Crawlstone.Ui/wwwroot/css/base.css");
        stylesheets.Should().NotContain(StyleSources.TokensFile);

        markup.Should().Contain("src/Crawlstone/Components/Routes.razor");

        code.Should().Contain("src/Crawlstone.Ui/Overlays/Dialogs/ModalBase.cs");
    }

    [Fact]
    public void Given_A_Style_String_In_A_Components_Code_It_Is_Read_At_Its_Line()
    {
        // Arrange
        var lines = new[] { "<p>Text</p>", "@code {", "    private string Style => \"width: 4px\";", "}" };

        // Act
        var declarations = StyleExpressions
            .DeclarationsIn(StyleSources.CSharpOf("src/Crawlstone/Components/Sample.razor", lines))
            .ToList();

        // Assert
        declarations.Should().Equal((3, "width: 4px"));
    }

    [Theory]
    [InlineData("#0F172A", "#0F172A")]
    [InlineData("0 1px 2px rgb(0 0 0 / 5%)", "1px")]
    [InlineData("oklch(0.5 0.1 250)", "oklch(...)")]
    [InlineData("light-dark(var(--a), var(--b))", "light-dark(...)")]
    [InlineData("solid white", "white")]
    [InlineData("Canvas", "Canvas")]
    [InlineData("var(--space-1, 4px)", "4px")]
    [InlineData("color 150ms ease", "150ms")]
    [InlineData("calc(100% - 1.5rem)", "1.5rem")]
    [InlineData("10PX", "10PX")]
    [InlineData("1e1px", "1e1px")]
    [InlineData("2.5E-1rem", "2.5E-1rem")]
    public void Given_A_Raw_Value_The_Scan_Reports_It(string value, string raw)
    {
        // Act
        var found = RawValues.In(value).ToList();

        // Assert
        found.Should().Contain(raw);
    }

    [Theory]
    [InlineData("var(--primary)")]
    [InlineData("0")]
    [InlineData("100%")]
    [InlineData("rotate(360deg)")]
    [InlineData("color-mix(in oklab, var(--primary) 20%, transparent)")]
    [InlineData("var(--icon-color, currentColor)")]
    [InlineData("\"Space Grotesk\", sans-serif")]
    [InlineData("url(\"../fonts/space-grotesk-latin.woff2\") format(\"woff2\")")]
    [InlineData("calc(var(--logo-height) * 0.28)")]
    [InlineData("repeat(auto-fill, minmax(var(--menu-min-width), 1fr))")]
    [InlineData("var(--mark)")]
    [InlineData("min(50cqi, 100vw)")]
    [InlineData("calc(100cqh - var(--space-2))")]
    public void Given_Tokens_And_Proportions_The_Scan_Reports_Nothing(string value)
    {
        // Act
        var found = RawValues.In(value).ToList();

        // Assert
        found.Should().BeEmpty();
    }

    [Theory]
    [InlineData(".a {\n  color: var(--x);\n  .b { margin: 4px; }\n}", "4px")]
    [InlineData("@media (min-width: 768px) {\n  .a { padding: 2rem; }\n}", "2rem")]
    [InlineData(".a {\n  gap: 3px;\n  &:hover { color: red; }\n}", "3px")]
    public void Given_A_Raw_Value_At_Any_Depth_The_Declarations_Hold_It(string css, string raw)
    {
        // Act
        var values = Css.Declarations(css).Select(declaration => declaration.Value).ToList();

        // Assert
        values.Should().Contain(value => value.Contains(raw));
    }

    [Fact]
    public void Given_An_At_Rule_Prelude_Its_Lengths_Are_No_Declaration()
    {
        // Act
        var values = Css.Declarations("@media (max-width: 768px) {\n  .a { gap: var(--space-2); }\n}").ToList();

        // Assert
        values.Should().ContainSingle();
        values[0].Value.Should().Be("var(--space-2)");
    }

    [Theory]
    [InlineData(".a {\n  .b { gap: var(--x); }\n}", 2)]
    [InlineData(".a {\n  &:hover { gap: var(--x); }\n}", 2)]
    [InlineData(".a {\n  @media (min-width: 768px) { gap: var(--x); }\n}", 2)]
    public void Given_A_Rule_Inside_A_Rule_The_Scan_Reports_Its_Line(string css, int line)
    {
        // Act
        var lines = Css.NestedRuleLines(css).ToList();

        // Assert
        lines.Should().Equal(line);
    }

    [Fact]
    public void Given_Rules_Inside_At_Rules_The_Scan_Reports_No_Nesting()
    {
        // Act
        var lines = Css.NestedRuleLines("@media (x) {\n  .a { gap: 0; }\n}\n@keyframes k {\n  to { opacity: 0; }\n}");

        // Assert
        lines.Should().BeEmpty();
    }

    [Theory]
    [InlineData("<div style=\"width: 4px\"></div>", "width: 4px")]
    [InlineData("<div style='width: 4px'></div>", "width: 4px")]
    [InlineData("<div STYLE=width:4px></div>", "width:4px")]
    public void Given_A_Style_Attribute_In_Any_Quotes_The_Scan_Reads_Its_Value(string markup, string value)
    {
        // Act
        var attributes = Markup.StyleAttributes(markup).ToList();

        // Assert
        attributes.Should().ContainSingle();
        attributes[0].Value.Should().Be(value);
    }

    [Theory]
    [InlineData("<div style=\"@($\"width: {size}px\")\"></div>", "1px")]
    [InlineData("<div style=\"height: @(rows * 2)rem\"></div>", "1rem")]
    [InlineData("<div style=\"gap: @(Gap)ms\"></div>", "1ms")]
    public void Given_A_Style_Built_By_A_Razor_Expression_A_Unit_After_It_Counts_As_Raw(string markup, string raw)
    {
        // Act
        var found = Markup
            .StyleAttributes(markup)
            .SelectMany(attribute => RawValues.In(StyleExpressions.Filled(attribute.Value)))
            .ToList();

        // Assert
        found.Should().Contain(raw);
    }

    [Fact]
    public void Given_A_Csharp_String_Holding_A_Declaration_The_Scan_Reads_It_With_Its_Holes_Filled()
    {
        // Act
        var declarations = StyleExpressions.DeclarationsIn("var style = $\"width: {size}px\";").ToList();

        // Assert
        declarations.Should().Equal((1, "width: 1px"));
    }

    [Theory]
    [InlineData("var message = $\"Failed: {reason}\";")]
    [InlineData("var address = \"http://localhost:5000\";")]
    [InlineData("var line = $\"{file}:{line}: {raw}\";")]
    public void Given_A_Csharp_String_That_Is_No_Declaration_The_Scan_Skips_It(string code)
    {
        // Act
        var declarations = StyleExpressions.DeclarationsIn(code).ToList();

        // Assert
        declarations.Should().BeEmpty();
    }

    [Fact]
    public void Given_A_Data_Attribute_Named_Like_Style_It_Is_No_Style_Attribute()
    {
        // Act
        var attributes = Markup.StyleAttributes("<div data-style=\"4px\"></div>").ToList();

        // Assert
        attributes.Should().BeEmpty();
    }

    [Theory]
    [InlineData("<div>\n<style>.a { color: red; }</style>\n</div>", 2)]
    [InlineData("<STYLE>.a {}</STYLE>", 1)]
    public void Given_A_Style_Element_The_Scan_Reports_Its_Line(string markup, int line)
    {
        // Act
        var lines = Markup.StyleElementLines(markup).ToList();

        // Assert
        lines.Should().Equal(line);
    }

    [Theory]
    [InlineData("@* <Button /> *@")]
    [InlineData("<!-- <Button /> -->")]
    [InlineData("@*\n<Button>Send</Button>\n*@")]
    public void Given_A_Commented_Example_Nothing_Of_It_Remains(string markup)
    {
        // Act
        var code = Markup.WithoutComments(markup);

        // Assert
        code.Should().NotContain("<Button");
    }
}
