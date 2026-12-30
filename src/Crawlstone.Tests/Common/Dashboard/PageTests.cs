using Crawlstone.Common.Navigation;

namespace Crawlstone.Tests.Common.Dashboard;

[Collection(nameof(AppTestCollection))]
public class PageTests(AppFixture fixture) : TestBase(fixture)
{
    public static TheoryData<string> Pages { get; } = [.. NavEntries.All.Select(entry => entry.Href)];

    [Theory]
    [MemberData(nameof(Pages))]
    public async Task Given_The_Development_Sign_In_Every_Page_Of_The_Navigation_Starts_In_The_Circuit(string href)
    {
        // Act
        var result = await Host.Scenario(scenario => scenario.Get.Url(href));

        // Assert
        var page = await result.ReadAsTextAsync();
        page.Should().Contain("""<!--Blazor:{"type":"server",""");
        page.Should().NotContain("<h1");
    }

    [Theory]
    [InlineData("localhost", 200)]
    [InlineData("127.0.0.1:5080", 200)]
    [InlineData("[::1]:5080", 200)]
    [InlineData("app.example", 400)]
    public async Task Given_The_Development_Sign_In_Only_A_Local_Host_Name_Is_Answered(string host, int statusCode)
    {
        // Act & Assert
        await Host.Scenario(scenario =>
        {
            scenario.Get.Url(NavEntries.Home);
            scenario.WithRequestHeader("Host", host);
            scenario.StatusCodeShouldBe(statusCode);
        });
    }

    // A board's rule for a control of the design system weighs the same as the control's own, so the later one wins
    [Fact]
    public async Task Given_The_Styles_Those_Of_The_Boards_Follow_The_Design_System()
    {
        // Act
        var result = await Host.Scenario(scenario => scenario.Get.Url("/Crawlstone.styles.css"));

        // Assert
        var styles = await result.ReadAsTextAsync();
        styles.Should().MatchRegex(@"(?s)Crawlstone\.Ui\.\w+\.bundle.*Crawlstone\.Dashboard\.\w+\.bundle");
    }

    [Fact]
    public async Task Given_An_Unknown_Address_The_Shell_Answers_With_A_404()
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url("/no-such-page");
            scenario.StatusCodeShouldBe(404);
        });

        // Assert
        var page = await result.ReadAsTextAsync();
        page.Should().Contain("""<!--Blazor:{"type":"server",""");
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
            scenario.WithRequestHeader("Cookie", "crawlstone-theme=dark");
        });

        // Assert
        var page = await result.ReadAsTextAsync();
        page.Should().Contain("""<html lang="en" data-theme="dark">""");
    }
}
