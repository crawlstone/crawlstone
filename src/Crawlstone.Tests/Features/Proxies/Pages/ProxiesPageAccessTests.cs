using Crawlstone.Tests.Infrastructure.Authentication.Support;

namespace Crawlstone.Tests.Features.Proxies.Pages;

public class ProxiesPageAccessTests(ProductionFixture fixture) : TestBase(fixture), IClassFixture<ProductionFixture>
{
    [Theory]
    [InlineData(ProductionFixture.RequiredGroup, 200)]
    [InlineData("staff", 302)]
    public async Task Given_A_Session_Only_A_Member_Of_The_Group_Gets_The_Page(string group, int status)
    {
        // Act & Assert
        await Host.Scenario(scenario =>
        {
            scenario.Get.Url("/proxies");
            scenario.SignedInWith(fixture, group);
            scenario.StatusCodeShouldBe(status);
        });
    }
}
