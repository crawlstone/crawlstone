using Crawlstone.Components.Documents;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;

namespace Crawlstone.Tests.Components.Documents;

public class ErrorDocumentTests : ComponentTestBase
{
    [Theory]
    [InlineData("/jobs", "?state=failed", "/jobs?state=failed")]
    [InlineData("//elsewhere.example/jobs", "", "/elsewhere.example/jobs")]
    public void Given_A_Failed_Address_Try_Again_Loads_It(string path, string query, string address)
    {
        // Arrange
        var http = new DefaultHttpContext();
        http.Request.QueryString = new QueryString(query);
        http.Features.Set<IExceptionHandlerPathFeature>(new ExceptionHandlerFeature
        {
            Path = path
        });

        // Act
        var cut = Render<ErrorDocument>(parameters => parameters.AddCascadingValue<HttpContext>(http));

        // Assert
        cut.Find(".document-actions a").TextContent.Trim().Should().Be("Try again");
        cut.Find(".document-actions a").GetAttribute("href").Should().Be(address);
        cut.FindAll("form").Should().BeEmpty();
    }

    [Fact]
    public void Given_No_Failed_Address_It_Offers_Activity_Only()
    {
        // Act
        var cut = Render<ErrorDocument>(parameters => parameters.AddCascadingValue<HttpContext>(
            new DefaultHttpContext()));

        // Assert
        cut.FindAll(".document-actions a").Should().ContainSingle();
        cut.Find(".document-actions a").TextContent.Trim().Should().Be("Go to activity");
    }
}
