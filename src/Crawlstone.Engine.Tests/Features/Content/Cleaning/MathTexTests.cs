using Crawlstone.Engine.Features.Content.Cleaning;
using Crawlstone.Engine.Features.Content.Dom;

namespace Crawlstone.Engine.Tests.Features.Content.Cleaning;

public class MathTexTests : UnitTestBase
{
    [Theory]
    [InlineData("<mfrac><mn>1</mn><mrow><mo>|</mo><mi>a</mi><mo>|</mo></mrow></mfrac>", @"\frac{1}{|a|}")]
    [InlineData("<msup><mi>x</mi><mn>2</mn></msup><mo>+</mo><msub><mi>y</mi><mi>i</mi></msub>", "{x}^{2}+{y}_{i}")]
    [InlineData("<munderover><mo>∑</mo><mi>i</mi><mi>n</mi></munderover>", "{∑}_{i}^{n}")]
    [InlineData("<msqrt><mi>a</mi><mi>b</mi></msqrt><mroot><mi>x</mi><mn>3</mn></mroot>", @"\sqrt{ab}\sqrt[3]{x}")]
    [InlineData("<mover><mi>f</mi><mo>^</mo></mover>", @"\hat{f}")]
    [InlineData("<mtable><mtr><mtd><mn>1</mn></mtd><mtd><mn>2</mn></mtd></mtr></mtable>", @"1 & 2 \\ ")]
    [InlineData("<mfenced><mi>a</mi><mi>b</mi></mfenced>", "(a,b)")]
    [InlineData("<mfenced open=\"[\" close=\"]\"><mi>a</mi></mfenced>", "[a]")]
    [InlineData("<mfenced open=\"{\" close=\"\"><mi>a</mi></mfenced>", @"\{a")]
    [InlineData("<mfrac><mi>a</mi></mfrac>", "a")]
    [InlineData("<semantics><mi>a</mi><annotation>plain</annotation></semantics>", "a")]
    public void Given_A_Formula_Without_Its_Source_It_Is_Written_As_Tex(string mathMl, string expected)
    {
        // Arrange
        var document = HtmlDom.Parse($"<math>{mathMl}</math>", Ct);

        // Act
        var tex = MathTex.Of(document.QuerySelector("math")!);

        // Assert
        tex.Should().Be(expected);
    }
}
