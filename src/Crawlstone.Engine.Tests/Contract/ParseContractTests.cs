using System.Text;
using Crawlstone.Engine.Tests.Contract.Support;
using Firecrawl.Exceptions;
using Firecrawl.Models;

namespace Crawlstone.Engine.Tests.Contract;

public class ParseContractTests(ContractFixture fixture) : ContractTestBase(fixture)
{
    [Fact]
    public async Task Given_A_File_The_Sdk_Gets_Its_Markdown_And_Its_Name()
    {
        // Arrange
        var client = await ClientAsync();
        var file = ParseFile.FromBytes("Käse.html", Encoding.UTF8.GetBytes(Scraping.Page), "text/html");
        var options = new ParseOptions
        {
            Formats = ["markdown", "links"]
        };

        // Act
        var document = await client.ParseAsync(file, options, Ct);

        // Assert
        document.Markdown.Should().Contain(Scraping.Text);
        document.Metadata!["sourceFile"].ToString().Should().Be("Käse.html");
    }

    [Fact]
    public async Task Given_A_File_Of_Another_Type_The_Sdk_Says_What_Crawlstone_Reads()
    {
        // Arrange
        var client = await ClientAsync();
        var file = ParseFile.FromBytes("a.rtf", Encoding.UTF8.GetBytes("{\\rtf1 x}"), "application/rtf");

        // Act
        var act = () => client.ParseAsync(file, options: null, Ct);

        // Assert
        var failure = await act.Should().ThrowAsync<FirecrawlException>();
        failure.Which.StatusCode.Should().Be(422);
        failure.Which.Message.Should().Contain("PDF, DOCX");
    }

    [Fact]
    public async Task The_Sdk_Lists_The_Formats()
    {
        // Arrange
        var client = await ClientAsync();

        // Act
        var formats = await client.GetParseFormatsAsync(Ct);

        // Assert
        formats.Should().OnlyContain(format => format.Available && format.MimeTypes!.Count > 0);
        formats.Select(format => format.Format).Should().Contain("docx");
    }
}
