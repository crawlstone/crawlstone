using Flint.Components.Shell.Navigation;

namespace Flint.Tests.Infrastructure.Rendering;

[Collection(nameof(AppTestCollection))]
public class PageTests(AppFixture fixture) : TestBase(fixture)
{
    public static TheoryData<string, string> Pages { get; } =
        [.. NavEntries.All.Select(entry => (entry.Href, entry.Title))];

    [Theory]
    [MemberData(nameof(Pages))]
    public async Task Given_The_Development_Sign_In_Every_Page_Of_The_Navigation_Opens(string href, string title)
    {
        // Act
        var result = await Host.Scenario(scenario => scenario.Get.Url(href));

        // Assert
        var page = await result.ReadAsTextAsync();
        page.Should().Contain($">{title}</h1>");
    }

    [Fact]
    public async Task Given_An_Unknown_Address_The_Shell_Says_So_With_A_404()
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url("/no-such-page");
            scenario.StatusCodeShouldBe(404);
        });

        // Assert
        var page = await result.ReadAsTextAsync();
        page.Should().Contain("There is no page at this address.");
    }

    [Fact]
    public async Task Given_An_Unknown_Api_Route_The_404_Is_Problem_Json()
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url("/api/v1/no-such-route");
            scenario.StatusCodeShouldBe(404);
        });

        // Assert
        result.Context.Response.ContentType.Should().StartWith("application/problem+json");
    }

    [Fact]
    public async Task Given_A_Dark_Theme_Cookie_The_Page_Starts_Dark()
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(NavEntries.Home);
            scenario.WithRequestHeader("Cookie", "flint-theme=dark");
        });

        // Assert
        var page = await result.ReadAsTextAsync();
        page.Should().Contain("""<html lang="en" data-theme="dark">""");
    }
}
