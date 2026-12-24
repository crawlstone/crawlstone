using Crawlstone.Engine.Features.Extraction.Schemas;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Features.Extraction.Support;

namespace Crawlstone.Engine.Tests.Features.Extraction.Schemas;

public class SchemaValidatorTests : UnitTestBase
{
    [Theory]
    [InlineData("""{"type":["string","null"]}""", "null", "1")]
    [InlineData("""{"type":"integer"}""", "2.0", "2.5")]
    [InlineData("""{"type":"number"}""", "2.5", "\"2\"")]
    [InlineData("""{"type":"boolean"}""", "false", "0")]
    [InlineData("""{"const":{"a":1}}""", """{"a":1.0}""", """{"a":2}""")]
    [InlineData("""{"enum":["a",null]}""", "null", "\"b\"")]
    [InlineData("""{"minimum":1,"maximum":3}""", "3", "4")]
    [InlineData("""{"exclusiveMinimum":1}""", "1.1", "1")]
    [InlineData("""{"exclusiveMaximum":3}""", "2", "3")]
    [InlineData("""{"multipleOf":0.1}""", "0.3", "0.35")]
    [InlineData("""{"minLength":1,"maxLength":1}""", "\"😀\"", "\"ab\"")]
    [InlineData("""{"pattern":"^\\d+$"}""", "\"12\"", "\"a\"")]
    [InlineData("""{"pattern":"^\\d{3}$"}""", "\"123\"", "\"123\\n\"")]
    [InlineData("""{"pattern":"^[\\d$]+$"}""", "\"1$\"", "\"１\"")]
    [InlineData("""{"pattern":"^\\w\\$$"}""", "\"a$\"", "\"ä$\"")]
    [InlineData("""{"pattern":"^[\\w-.]+@[\\d-.]+$"}""", "\"a.b-c@1.2\"", "\"a+b@1\"")]
    [InlineData("""{"pattern":"^[.-\\w]+$"}""", "\".-a\"", "\"/\"")]
    [InlineData("""{"pattern":"^[x\\-\\d]+$"}""", "\"x-1\"", "\"y\"")]
    [InlineData("""{"pattern":"^[\\w-~]$"}""", "\"~\"", "\"{\"")]
    [InlineData("""{"required":["a"]}""", """{"a":null}""", "{}")]
    [InlineData("""{"properties":{"a":{"type":"string"}}}""", """{"b":1}""", """{"a":1}""")]
    [InlineData("""{"properties":{"a":true},"additionalProperties":false}""", """{"a":1}""", """{"b":1}""")]
    [InlineData("""{"additionalProperties":{"type":"string"}}""", """{"b":"1"}""", """{"b":1}""")]
    [InlineData("""{"patternProperties":{"^x":{"type":"string"}},"additionalProperties":false}""", """{"x1":"1"}""", """{"x1":1}""")]
    [InlineData("""{"propertyNames":{"maxLength":1}}""", """{"b":1}""", """{"bc":1}""")]
    [InlineData("""{"minProperties":1,"maxProperties":1}""", """{"b":1}""", """{"b":1,"c":2}""")]
    [InlineData("""{"dependentRequired":{"a":["b"]}}""", """{"a":1,"b":1}""", """{"a":1}""")]
    [InlineData("""{"dependentSchemas":{"a":{"required":["b"]}}}""", """{"b":1}""", """{"a":1}""")]
    [InlineData("""{"items":{"type":"string"},"minItems":1}""", """["a"]""", """["a",1]""")]
    [InlineData("""{"prefixItems":[{"type":"string"}],"items":false}""", """["a"]""", """["a",1]""")]
    [InlineData("""{"items":[{"type":"string"}],"additionalItems":false}""", """["a"]""", """["a",1]""")]
    [InlineData("""{"contains":{"type":"string"},"maxContains":1}""", """["a",1]""", """["a","b"]""")]
    [InlineData("""{"uniqueItems":true}""", "[1,2]", "[1,1.0]")]
    [InlineData("""{"uniqueItems":true}""", """[{"a":1,"b":[2]},{"a":1},null,"1"]""", """[{"a":1,"b":[2]},{"b":[2.0],"a":1}]""")]
    [InlineData("""{"allOf":[{"minimum":1},{"maximum":2}]}""", "2", "3")]
    [InlineData("""{"anyOf":[{"type":"string"},{"type":"null"}]}""", "null", "3")]
    [InlineData("""{"oneOf":[{"minimum":1},{"maximum":2}]}""", "3", "2")]
    [InlineData("""{"not":{"type":"string"}}""", "3", "\"3\"")]
    [InlineData("""{"if":{"type":"string"},"then":{"minLength":2},"else":{"minimum":2}}""", "2", "\"a\"")]
    [InlineData("""{"$ref":"#/$defs/a~1b","$defs":{"a/b":{"type":"string"}}}""", "\"a\"", "1")]
    [InlineData("""{"$ref":"#/$defs/%C3%A4","$defs":{"ä":{"type":"string"}}}""", "\"a\"", "1")]
    [InlineData("""{"$defs":{"a":{"anyOf":[{"$ref":"#/$defs/b"}]},"b":{"type":"string"}},"items":{"$ref":"#/$defs/a"}}""", "[\"a\"]", "[1]")]
    public void A_Keyword_Tells_Fitting_From_Unfit(string schema, string fitting, string unfit)
    {
        // Act
        var none = ProblemsOf(schema, fitting);
        var some = ProblemsOf(schema, unfit);

        // Assert
        SchemaRules.ProblemOf(ExtractorBench.Schema(schema)).Should().BeNull();
        none.Should().BeEmpty();
        some.Should().NotBeEmpty();
    }

    [Fact]
    public void Given_A_Schema_Of_Itself_Every_Level_Is_Checked()
    {
        // Arrange
        const string tree =
            """{"type":"object","required":["name"],"properties":{"children":{"type":"array","items":{"$ref":"#"}}}}""";

        // Act
        var problems = ProblemsOf(tree, """{"name":"a","children":[{"name":"b","children":[{}]}]}""");

        // Assert
        problems.Should().Equal("`$.children[0].children[0]` needs the property `name`.");
    }

    [Fact]
    public void Given_Many_Mistakes_The_First_Ten_Are_Told()
    {
        // Act
        var problems = ProblemsOf("""{"items":{"type":"string"}}""", "[1,2,3,4,5,6,7,8,9,10,11,12]");

        // Assert
        problems.Should().HaveCount(10);
    }

    [Fact]
    public void Given_Thousands_Of_Different_Items_They_Are_Unique()
    {
        // Act
        var items = string.Join(",", Enumerable.Range(0, 5_000).Select(item => $"\"item {item}\""));
        var problems = ProblemsOf("""{"uniqueItems":true}""", $"[{items}]");

        // Assert
        problems.Should().BeEmpty();
    }

    [Fact]
    public void Given_Alternatives_That_Double_With_Each_Level_It_Gives_Up()
    {
        // Arrange
        var levels = Enumerable.Range(0, 40).Select(level =>
            $$"""
            "d{{level}}":{"anyOf":[{"$ref":"#/$defs/d{{level + 1}}"},{"$ref":"#/$defs/d{{level + 1}}"}]}
            """);
        var schema = $$$"""{"$ref":"#/$defs/d0","$defs":{ {{{string.Join(",", levels)}}},"d40":{"type":"string"} }}""";

        // Act
        var act = () => ProblemsOf(schema, "1");

        // Assert
        act.Should().Throw<CrawlstoneException>();
    }

    [Fact]
    public void Given_A_Pattern_That_Never_Ends_It_Gives_Up()
    {
        // Act
        var act = () => ProblemsOf("""{"pattern":"^(a+)+$"}""", $"\"{new string('a', 60)}!\"");

        // Assert
        act.Should().Throw<CrawlstoneException>();
    }

    // A check has to end by itself
    private static IReadOnlyList<string> ProblemsOf(string schema, string value)
    {
        var validator = new SchemaValidator(ExtractorBench.Schema(schema));

        return ThreadWork.Within(Timeouts.LinearWork, () => validator.ProblemsOf(ExtractorBench.Schema(value), Ct));
    }
}
