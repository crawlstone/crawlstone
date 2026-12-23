using Crawlstone.Infrastructure.Authorization;
using Crawlstone.Tests.Infrastructure.Authentication.Support;

namespace Crawlstone.Tests.Features.Settings.Pages;

// Who gets the settings and audit pages at all
[Collection(nameof(ProductionTestCollection))]
public class DashboardPagesAccessTests(ProductionFixture fixture) : TestBase(fixture)
{
    [Theory]
    [InlineData("/settings")]
    [InlineData("/settings/search")]
    [InlineData("/audit-log")]
    public async Task Given_A_Session_Without_The_Required_Group_The_Page_Is_Denied(string route)
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(route);
            scenario.SignedInWith(Fixture, "staff");
            scenario.StatusCodeShouldBe(302);
        });

        // Assert
        result.Context.Response.Headers.Location.ToString().Should().Be(AnonymousRoutes.AccessDenied);
    }
}
