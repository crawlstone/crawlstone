using System.Text.Json;
using Crawlstone.Engine.Features.Extraction.Schemas;
using Crawlstone.Engine.Tests.Features.Extraction.Support;

namespace Crawlstone.Engine.Tests.Features.Extraction.Schemas;

public class SchemaRulesTests : UnitTestBase
{
    [Theory]
    [InlineData("[]", "must be an object")]
    [InlineData("""{"type":"text"}""", "`type`")]
    [InlineData("""{"type":[]}""", "`type`")]
    [InlineData("""{"properties":[]}""", "`properties`")]
    [InlineData("""{"properties":{"a":1}}""", "`#/properties/a` must be a schema")]
    [InlineData("""{"required":true}""", "`required`")]
    [InlineData("""{"minimum":"1"}""", "`minimum`")]
    [InlineData("""{"exclusiveMinimum":true}""", "`exclusiveMinimum`")]
    [InlineData("""{"minLength":-1}""", "`minLength`")]
    [InlineData("""{"multipleOf":0}""", "`multipleOf`")]
    [InlineData("""{"enum":"a"}""", "`enum`")]
    [InlineData("""{"pattern":"("}""", "`pattern`")]
    [InlineData("""{"patternProperties":{"(":{}}}""", "`patternProperties`")]
    [InlineData("""{"items":{"unevaluatedProperties":false}}""", "`unevaluatedProperties`")]
    [InlineData("""{"title":"\ud800"}""", "valid")]
    [InlineData("""{"\ud800":1}""", "valid")]
    [InlineData("""{"$ref":"https://example.org/schema.json"}""", "`$ref`")]
    [InlineData("""{"$ref":"file:///etc/passwd"}""", "`$ref`")]
    [InlineData("""{"$ref":"#/$defs/a"}""", "`$ref`")]
    [InlineData("""{"$ref":1}""", "`$ref`")]
    [InlineData("""{"type":"string","type":5}""", "each once")]
    [InlineData("""{"type":["null","null","null","null","null","null","null","null"]}""", "`type`")]
    [InlineData("""{"anyOf":[]}""", "`anyOf`")]
    [InlineData("""{"enum":[]}""", "`enum`")]
    [InlineData("""{"$defs":{"a":{"$id":"b"}}}""", "`$id`")]
    [InlineData("""{"$ref":"#"}""", "circle")]
    [InlineData("""{"$defs":{"a":{"allOf":[{"$ref":"#/$defs/a"}]}}}""", "circle")]
    [InlineData("""{"$defs":{"a":{"not":{"$ref":"#/$defs/b"}},"b":{"if":{"$ref":"#/$defs/a"}}}}""", "circle")]
    public void Given_An_Invalid_Schema_It_Says_What_Is_Wrong(string schema, string told)
    {
        // Act
        var problem = SchemaRules.ProblemOf(ExtractorBench.Schema(schema));

        // Assert
        problem.Should().Contain(told);
    }

    [Theory]
    [InlineData("""{"properties":{"Authorization: Bearer x":5}}""", "`#/properties/Authorization…` must")]
    [InlineData("""{"properties":{"Authorization/x":5}}""", "`#/properties/Authorization…` must")]
    [InlineData("""{"properties":{"a~b":5}}""", "`#/properties/a~0b` must")]
    [InlineData("""{"$defs":{"Basic x":{"items":{"type":5}}}}""", "`#/$defs/Basic…/items` has a `type`")]
    public void Given_A_Name_That_May_Be_A_Header_Line_The_Place_Is_Told_Without_Its_Value(string schema, string told)
    {
        // Act
        var problem = SchemaRules.ProblemOf(ExtractorBench.Schema(schema));

        // Assert
        problem.Should().Contain(told);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"$schema":"https://json-schema.org/draft/2020-12/schema","$id":"https://a.test/b","format":"x"}""")]
    [InlineData("""{"properties":{"$ref":{"type":"string"},"type":{"enum":[1]}}}""")]
    [InlineData("""{"$defs":{"a":{"properties":{"next":{"anyOf":[{"$ref":"#/$defs/a"},{"type":"null"}]}}}}}""")]
    public void Given_A_Valid_Schema_It_Has_No_Problem(string schema)
    {
        // Act
        var problem = SchemaRules.ProblemOf(ExtractorBench.Schema(schema));

        // Assert
        problem.Should().BeNull();
    }

    [Theory]
    [InlineData(9, true)]
    [InlineData(10, false)]
    public void Given_Nested_Objects_Twenty_Levels_Are_Taken(int objects, bool isTaken)
    {
        // Arrange
        var schema = "{}";
        for (var level = 0; level < objects; level++) schema = $$$"""{"properties":{"a":{{{schema}}}}}""";

        // Act
        var problem = SchemaRules.ProblemOf(ExtractorBench.Schema(schema));

        // Assert
        (problem is null).Should().Be(isTaken);
    }

    [Fact]
    public void Given_More_Than_64_Kilobytes_It_Is_Refused()
    {
        // Act
        var problem = SchemaRules.ProblemOf(JsonSerializer.SerializeToElement(new { title = new string('x', 65_536) }));

        // Assert
        problem.Should().Contain("64 KB");
    }

    [Fact]
    public void Given_Many_Spellings_Of_One_Reference_Each_Place_Is_Judged_Once()
    {
        // Arrange
        var targets = Enumerable.Range(0, 1_000).Select(index => $"\"p{index}\":{{}}");
        var references = Enumerable.Range(0, 1_000).Select(SpellingOf);
        var schema =
            $$$"""{"$defs":{"abcdefghij":{"properties":{ {{{string.Join(",", targets)}}} } }},"items":[{{{string.Join(",", references)}}}]}""";

        // Act
        var problem = ThreadWork.Within(
            Timeouts.LinearWork, () => SchemaRules.ProblemOf(ExtractorBench.Schema(schema)));

        // Assert
        problem.Should().BeNull();
    }

    [Fact]
    public void Given_A_Long_Chain_It_Is_Refused_And_Not_Followed_Again_And_Again()
    {
        // Arrange
        var levels = Enumerable.Range(0, 60).Select(level =>
            $$"""
            "d{{level}}":{"anyOf":[{"$ref":"#/$defs/d{{level + 1}}"},{"$ref":"#/$defs/d{{level + 1}}"}]}
            """);

        // Act
        var schema = $$$"""{"$defs":{ {{{string.Join(",", levels)}}},"d60":{} }}""";
        var problem = SchemaRules.ProblemOf(ExtractorBench.Schema(schema));

        // Assert
        problem.Should().Contain("more than 50");
    }

    // Every bit of the number says whether a letter is escaped
    private static string SpellingOf(int number)
    {
        var letters = "abcdefghij".Select((letter, index) =>
            (number >> index & 1) == 1 ? $"%{(int)letter:X2}" : letter.ToString());

        return $$"""{"$ref":"#/$defs/{{string.Concat(letters)}}"}""";
    }
}
