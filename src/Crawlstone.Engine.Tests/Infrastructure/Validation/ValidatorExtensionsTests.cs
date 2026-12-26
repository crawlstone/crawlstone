using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Infrastructure.Validation;
using FluentValidation;

namespace Crawlstone.Engine.Tests.Infrastructure.Validation;

public class ValidatorExtensionsTests
{
    [Fact]
    public void Given_Nested_And_Indexed_Paths_Each_Name_Is_Written_As_The_Api_Does()
    {
        // Arrange
        var validator = new InlineValidator<Request>();
        validator.RuleFor(request => request.Browser.WaitForSelector).NotEmpty();
        validator.RuleForEach(request => request.IncludePaths).NotEmpty();
        validator.RuleFor(request => request.Webhook.Url).NotEmpty();
        var request = new Request(new Browser(""), ["a", "b", ""], new Webhook(""));

        // Act
        var exception = Record.Exception(() => validator.ValidateOrRefuse(request));

        // Assert
        var error = exception.Should().BeOfType<CrawlstoneException>().Which.Error;
        error.Details!.Keys.Should().Equal("browser.waitForSelector", "includePaths[2]", "webhook.url");
    }

    private sealed record Request(Browser Browser, string[] IncludePaths, Webhook Webhook);

    private sealed record Browser(string WaitForSelector);

    private sealed record Webhook(string Url);
}
