using System.Text.Json.Nodes;
using AngleSharp.Html.Parser;
using Crawlstone.Tests.Testing.Http;

namespace Crawlstone.Tests.Components.Pages;

[Collection(nameof(AppTestCollection))]
public class BrandLinksTests(AppFixture fixture) : TestBase(fixture)
{
    [Fact]
    public async Task Given_A_Document_Without_A_Session_Every_Icon_It_Links_Is_There()
    {
        // Arrange
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(FailingEndpoints.Page);
            scenario.StatusCodeShouldBe(500);
        });
        var document = new HtmlParser().ParseDocument(await result.ReadAsTextAsync());
        var icons = document
            .QuerySelectorAll("link[rel=icon], link[rel=apple-touch-icon], link[rel=manifest]")
            .Select(link => link.GetAttribute("href")!)
            .ToList();

        // Act
        foreach (var icon in icons)
            await Host.Scenario(scenario => scenario.Get.Url(icon));

        // Assert
        icons.Should().HaveCount(7);
    }

    [Fact]
    public async Task Given_A_Document_Its_Logo_Is_Looked_For_At_The_Root()
    {
        // Act
        var result = await Host.Scenario(scenario =>
        {
            scenario.Get.Url(FailingEndpoints.Page);
            scenario.StatusCodeShouldBe(500);
        });
        var document = new HtmlParser().ParseDocument(await result.ReadAsTextAsync());

        // Assert
        document.QuerySelector("base")!.GetAttribute("href").Should().Be("/");
        document.QuerySelector(".logo image")!.GetAttribute("href").Should().StartWith("_content/");
    }

    [Fact]
    public async Task Given_The_Manifest_Its_Icons_Are_There()
    {
        // Arrange
        var manifest = await Host.Scenario(scenario => scenario.Get.Url("/site.webmanifest"));
        var icons = JsonNode.Parse(await manifest.ReadAsTextAsync())!["icons"]!.AsArray();

        // Act
        foreach (var icon in icons)
            await Host.Scenario(scenario => scenario.Get.Url(icon!["src"]!.GetValue<string>()));

        // Assert
        icons.Should().NotBeEmpty();
    }
}
