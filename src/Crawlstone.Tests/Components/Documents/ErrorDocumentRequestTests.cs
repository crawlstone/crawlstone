using Crawlstone.Tests.Testing.Http;

namespace Crawlstone.Tests.Components.Documents;

[Collection(nameof(AppTestCollection))]
public class ErrorDocumentRequestTests(AppFixture fixture) : TestBase(fixture)
{
    [Fact]
    public async Task Given_A_Page_That_Throws_Try_Again_Links_Its_Address()
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(FailingEndpoints.Page);
            scenario.StatusCodeShouldBe(500);
        });

        // Assert
        var document = await result.ReadAsTextAsync();
        document.Should().Contain($"href=\"{FailingEndpoints.Page}\"");
    }
}
