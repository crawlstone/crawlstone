using System.Text;
using Crawlstone.Engine.Features.Content.Decoding;
using Crawlstone.Engine.Tests.Features.Content.Support;

namespace Crawlstone.Engine.Tests.Features.Content.Decoding;

public class TextDecoderTests : UnitTestBase
{
    private const string Text = "<p>Grüße</p>";

    [Fact]
    public void Given_A_Byte_Order_Mark_It_Wins_Over_The_Header()
    {
        // Arrange
        byte[] body = [.. Encoding.UTF8.Preamble, .. Encoding.UTF8.GetBytes(Text)];
        var source = ContentSources.Of(body, "text/html; charset=windows-1251");

        // Act
        var decoded = TextDecoder.Decode(source);

        // Assert
        decoded.Should().Be(Text);
    }

    [Fact]
    public void Given_A_Header_Charset_It_Wins_Over_The_Meta_Tag()
    {
        // Arrange
        const string html = "<meta charset=utf-8><p>Grüße</p>";
        var source = ContentSources.Of(Encoding.Latin1.GetBytes(html), "text/html; charset=ISO-8859-1");

        // Act
        var decoded = TextDecoder.Decode(source);

        // Assert
        decoded.Should().Be(html);
    }

    [Theory]
    [InlineData("<meta charset=\"koi8-r\">")]
    [InlineData("<meta http-equiv=\"Content-Type\" content=\"text/html; charset=koi8-r\">")]
    public void Given_Only_A_Meta_Tag_Its_Charset_Is_Read(string meta)
    {
        // Arrange
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var html = meta + "<p>Привет</p>";
        var source = ContentSources.Of(Encoding.GetEncoding("koi8-r").GetBytes(html));

        // Act
        var decoded = TextDecoder.Decode(source);

        // Assert
        decoded.Should().Be(html);
    }

    [Fact]
    public void Given_A_Meta_Tag_Past_The_First_Kilobyte_It_Is_Not_Read()
    {
        // Arrange
        var html = "<!--" + new string('x', 1_100) + "--><meta charset=koi8-r><p>Grüße</p>";

        // Act
        var decoded = TextDecoder.Decode(ContentSources.Html(html));

        // Assert
        decoded.Should().Be(html);
    }

    [Theory]
    [InlineData("text/html")]
    [InlineData("text/html; charset=no-such-charset")]
    [InlineData("text/html; charset=utf-7")]
    public void Given_No_Known_Charset_Valid_Utf8_Is_Read_As_Utf8(string contentType)
    {
        // Act
        var decoded = TextDecoder.Decode(ContentSources.Of(Encoding.UTF8.GetBytes(Text), contentType));

        // Assert
        decoded.Should().Be(Text);
    }

    [Fact]
    public void Given_No_Charset_And_Invalid_Utf8_It_Is_Read_As_Windows_1252()
    {
        // Arrange
        byte[] body = [0x93, 0x68, 0x69, 0x94];

        // Act
        var decoded = TextDecoder.Decode(ContentSources.Of(body));

        // Assert
        decoded.Should().Be("“hi”");
    }

    [Fact]
    public void Given_A_Rendered_Page_Its_Meta_Charset_Is_Ignored()
    {
        // Arrange
        const string html = "<meta charset=iso-8859-1><p>Grüße</p>";
        var source = ContentSources.Of(Encoding.UTF8.GetBytes(html), rendered: true);

        // Act
        var decoded = TextDecoder.Decode(source);

        // Assert
        decoded.Should().Be(html);
    }
}
