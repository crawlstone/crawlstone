using System.Text;
using Flint.Features.Content;
using Flint.Features.Content.Decoding;
using Flint.Tests.Features.Content.Support;

namespace Flint.Tests.Features.Content.Decoding;

public class ContentSnifferTests : UnitTestBase
{
    [Theory]
    [InlineData("%PDF-1.7", "text/html", DocumentKind.Pdf)]
    [InlineData("<p>x</p>", "text/html; charset=utf-8", DocumentKind.Html)]
    [InlineData("{}", "application/problem+json", DocumentKind.Json)]
    [InlineData("<a/>", "application/rss+xml", DocumentKind.Xml)]
    [InlineData("# x", "text/markdown", DocumentKind.Markdown)]
    [InlineData("<p>x</p>", "text/plain", DocumentKind.Text)]
    [InlineData("GIF89a", "image/gif", DocumentKind.Unsupported)]
    [InlineData("  <!doctype html>", null, DocumentKind.Html)]
    [InlineData("<?xml version=\"1.0\"?><a/>", "application/octet-stream", DocumentKind.Xml)]
    [InlineData("[1]", null, DocumentKind.Json)]
    [InlineData("plain words", null, DocumentKind.Text)]
    [InlineData("a\0b", "application/octet-stream", DocumentKind.Unsupported)]
    public void Given_A_Body_And_A_Type_The_Kind_Is_Told(string body, string? contentType, DocumentKind kind)
    {
        // Act
        var told = ContentSniffer.KindOf(ContentSources.Of(Encoding.UTF8.GetBytes(body), contentType));

        // Assert
        told.Should().Be(kind);
    }
}
