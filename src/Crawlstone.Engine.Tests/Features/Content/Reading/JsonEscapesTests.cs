using Crawlstone.Engine.Features.Content.Reading;

namespace Crawlstone.Engine.Tests.Features.Content.Reading;

public class JsonEscapesTests : UnitTestBase
{
    [Theory]
    [InlineData("""{"a":"x\u0000y"}""", """{"a":"xy"}""")]
    [InlineData("""{"a":"\ud83d\ude00"}""", """{"a":"\ud83d\ude00"}""")]
    [InlineData("""{"a":"\ud83d!"}""", """{"a":"!"}""")]
    [InlineData("""{"a":"\ude00\u00e9"}""", """{"a":"\u00e9"}""")]
    [InlineData("""{"a":"\\u0000 \n \u00zz"}""", """{"a":"\\u0000 \n \u00zz"}""")]
    [InlineData("""{"a":"b"}\""", """{"a":"b"}\""")]
    [InlineData("""\u12\""", """\u12\""")]
    public void Given_Escapes_Only_Those_That_Can_Not_Be_Stored_Go(string json, string expected)
    {
        // Act
        var kept = JsonEscapes.WithoutUnstorable(json);

        // Assert
        kept.Should().Be(expected);
    }
}
