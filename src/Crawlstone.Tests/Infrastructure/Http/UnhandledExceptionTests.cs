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

    [Fact]
    public async Task Given_An_Api_Endpoint_That_Throws_The_Answer_Is_Problem_Json()
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(FailingEndpoints.Api);
            scenario.StatusCodeShouldBe(500);
        });

        // Assert
        var problem = await result.ReadAsTextAsync();
        problem.Should().NotContain(FailingEndpoints.Message);
        result.Context.Response.ContentType.Should().StartWith("application/problem+json");
    }
}
