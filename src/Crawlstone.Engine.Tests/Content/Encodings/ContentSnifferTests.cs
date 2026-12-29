using System.Text;
using Crawlstone.Engine.Content.Encodings;
using Crawlstone.Engine.Tests.Content.Support;

namespace Crawlstone.Engine.Tests.Content.Encodings;

public class ContentSnifferTests : UnitTestBase
{
    [Theory]
    [InlineData("%PDF-1.7", "text/html", DocumentKind.Pdf)]
    [InlineData("<p>x</p>", "text/html; charset=utf-8", DocumentKind.Html)]
    [InlineData("<p>x</p>", "text/html, text/html", DocumentKind.Html)]
    [InlineData("<p>x</p>", "text/html charset=utf-8", DocumentKind.Html)]
    [InlineData("{}", "application/problem+json", DocumentKind.Json)]
    [InlineData("<a/>", "application/rss+xml", DocumentKind.Xml)]
    [InlineData("# x", "text/markdown", DocumentKind.Markdown)]
    [InlineData("<p>x</p>", "text/plain", DocumentKind.Text)]
    [InlineData("GIF89a", "image/gif", DocumentKind.Unsupported)]
    [InlineData("  <!doctype html>", null, DocumentKind.Html)]
    [InlineData("<?xml version=\"1.0\"?><a/>", "application/octet-stream", DocumentKind.Xml)]
    [InlineData("[1]", null, DocumentKind.Json)]
    [InlineData("plain words", null, DocumentKind.Text)]
    [InlineData("{\\rtf1 x}", "application/octet-stream", DocumentKind.Unsupported)]
    [InlineData("a\0b", "application/octet-stream", DocumentKind.Unsupported)]
    [InlineData("\n\n%PDF-1.4", "application/pdf", DocumentKind.Pdf)]
    [InlineData("<p>%PDF-1.4 starts a PDF</p>", "text/html", DocumentKind.Html)]
    [InlineData("<!doctype html><p>Sign in", "application/pdf", DocumentKind.Html)]
    [InlineData("", "application/pdf", DocumentKind.Unsupported)]
    [InlineData("Error 7", "application/msword", DocumentKind.Unsupported)]
    [InlineData("PK\u0003\u0004 word/document.xml", "text/html", DocumentKind.Docx)]
    [InlineData("PK\u0003\u0004 xl/workbook.xml", "application/zip", DocumentKind.Xlsx)]
    [InlineData("PK\u0003\u0004 ppt/presentation.xml", null, DocumentKind.Pptx)]
    [InlineData("PK\u0003\u0004 word/document.xml xl/workbook.xml", null, DocumentKind.Docx)]
    [InlineData("PK\u0003\u0004 xl/workbook.xml word/document.xml", null, DocumentKind.Xlsx)]
    [InlineData("PK\u0003\u0004 xl/workbook.bin", "application/zip", DocumentKind.Unsupported)]
    public void Given_A_Body_And_A_Type_The_Kind_Is_Told(string body, string? contentType, DocumentKind kind)
    {
        // Act
        var told = ContentSniffer.KindOf(ContentSources.Of(Encoding.UTF8.GetBytes(body), contentType));

        // Assert
        told.Should().Be(kind);
    }
}
