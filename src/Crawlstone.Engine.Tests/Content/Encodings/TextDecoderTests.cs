using System.Text;
using Crawlstone.Engine.Content.Encodings;
using Crawlstone.Engine.Tests.Content.Support;

namespace Crawlstone.Engine.Tests.Content.Encodings;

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

    [Theory]
    [InlineData("euc-kr", 949, "똠방각하")]
    [InlineData("windows-949", 949, "한국어")]
    [InlineData("cp1251", 1251, "Привет")]
    [InlineData("windows-31j", 932, "髙橋①")]
    [InlineData("iso-8859-9", 1254, "“İğne”")]
    [InlineData("iso8859-1", 1252, "“Grüße”")]
    [InlineData("chinese", 54936, "你好€")]
    public void Given_A_Label_It_Is_Read_As_Browsers_Do(string label, int codePage, string text)
    {
        // Arrange
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var body = Encoding.GetEncoding(codePage).GetBytes(text);

        // Act
        var decoded = TextDecoder.Decode(ContentSources.Of(body, $"text/html; charset={label}"));

        // Assert
        decoded.Should().Be(text);
    }

    [Fact]
    public void Given_Broken_Utf8_Under_The_Label_Utf8_The_Rest_Is_Still_Read()
    {
        // Arrange
        byte[] body = [.. Encoding.UTF8.GetBytes(Text), 0xc3];

        // Act
        var decoded = TextDecoder.Decode(ContentSources.Of(body, "text/html; charset=utf8"));

        // Assert
        decoded.Should().Be(Text + "\uFFFD");
    }

    [Fact]
    public void Given_Only_An_Xml_Declaration_Its_Encoding_Is_Read()
    {
        // Arrange
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        const string feed = "<?xml version=\"1.0\" encoding='windows-1251'?><rss><title>Привет</title></rss>";
        var body = Encoding.GetEncoding(1251).GetBytes(feed);

        // Act
        var decoded = TextDecoder.Decode(ContentSources.Of(body, "application/rss+xml"));

        // Assert
        decoded.Should().Be(feed);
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
