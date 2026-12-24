using Crawlstone.Tests.Testing.Http;

namespace Crawlstone.Tests.Infrastructure.Http;

[Collection(nameof(AppTestCollection))]
public class UnhandledExceptionTests(AppFixture fixture) : TestBase(fixture)
{
    [Fact]
    public async Task Given_A_Page_That_Throws_The_Error_Document_Answers()
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(FailingEndpoints.Page);
            scenario.StatusCodeShouldBe(500);
        });

        // Assert
        var document = await result.ReadAsTextAsync();
        document.Should().Contain("<h1>Page failed to load</h1>");
        document.Should().NotContain(FailingEndpoints.Message);
    }
}
