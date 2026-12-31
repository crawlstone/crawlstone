using Crawlstone.Components.Playground;
using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Scrape.Files;
using Crawlstone.Engine.Scrape.Results;
using Crawlstone.Dashboard.Playground.Results;
using Crawlstone.Tests.Components.Playground.Support;

namespace Crawlstone.Tests.Components.Playground;

public class PlaygroundPageTests : PlaygroundPageTestBase
{
    [Fact]
    public void Given_No_Run_Yet_It_Says_What_To_Do_And_Offers_An_Example()
    {
        // Act
        var cut = RenderPage();

        // Assert
        cut.Find(".empty-state").TextContent.Should().Contain("Enter an address");
        cut.HasButton("Use example.com").Should().BeTrue();
    }

    [Fact]
    public void Given_A_Link_With_A_Request_It_Fills_The_Fields_And_Runs_Nothing()
    {
        // Act
        var cut = RenderPage($"?url={Uri.EscapeDataString(Playground.Address)}&mobile=true");

        // Assert
        cut.Labelled("Address").GetAttribute("value").Should().Be(Playground.Address);
        cut.Labelled("As a phone").GetAttribute("aria-checked").Should().Be("true");
        Scraper.Asked.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_No_Address_It_Says_So_At_The_Field_And_Runs_Nothing()
    {
        // Arrange
        var cut = RenderPage();

        // Act
        await cut.Find("form.bar").SubmitAsync();

        // Assert
        cut.Find(".bar .form-field-error").TextContent.Trim().Should().Be("Enter an address, such as example.com.");
        Scraper.Asked.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_Several_Wrong_Options_Each_Field_Says_So_At_Once()
    {
        // Arrange
        var cut = RenderPage("?url=example.com&wait=soon&timeout=5&country=x1");

        // Act
        await cut.Find("form.bar").SubmitAsync();
        var problems = cut.FindAll(".form-field-error").Select(error => error.TextContent.Trim());

        // Assert
        problems.Should().BeEquivalentTo(
            "Enter a whole number.",
            "The timeout must be between 1000 and 300000 milliseconds.",
            "The country must be a two-letter code, such as “at”.");
    }

    [Theory]
    [InlineData(true, "", true)]
    [InlineData(false, "", false)]
    [InlineData(false, "&proxy=Always", true)]
    public void The_Options_For_A_Proxy_Show_Where_There_Is_One_Or_One_Is_Asked_For(
        bool hasProxies, string query, bool isShown)
    {
        // Arrange
        Proxies.HasProxies = hasProxies;

        // Act
        var cut = RenderPage($"?mobile=true{query}");
        var labels = cut.FindAll("label").Select(label => label.TextContent.Trim()).ToList();

        // Assert
        labels.Contains("Use a proxy").Should().Be(isShown);
        labels.Contains("Country").Should().Be(isShown);
    }

    [Fact]
    public async Task The_Signed_In_Person_Is_The_Caller()
    {
        // Act
        await StartScrapeAsync();

        // Assert
        Scraper.Asked[0].Caller.Should().Be(new Caller(CallerKind.User, null, Person));
        Scraper.Asked[0].Request.Url.Should().Be(new Uri(Playground.Address));
    }

    [Fact]
    public async Task Given_A_Second_Submit_While_It_Runs_There_Is_One_Run()
    {
        // Arrange
        var cut = await StartScrapeAsync();

        // Act
        await cut.Find("form.bar").SubmitAsync();

        // Assert
        Scraper.Asked.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_Typed_Option_The_Address_Holds_It_Once_The_Typing_Pauses()
    {
        // Arrange
        var cut = RenderPage();

        // Act
        await cut.Labelled("Address").InputAsync(Playground.Address);
        var before = Navigation.Uri;
        Clock.Advance(TimeSpan.FromSeconds(1));

        // Assert
        before.Should().NotContain("url=");
        await cut.WaitForAssertionAsync(
            () => Navigation.Uri.Should().EndWith($"?url={Uri.EscapeDataString(Playground.Address)}"));
    }

    [Fact]
    public async Task Given_A_Page_Left_Before_The_Typing_Pauses_Nobody_Is_Brought_Back()
    {
        // Arrange
        var cut = RenderPage();
        await cut.Labelled("Address").InputAsync(Playground.Address);

        // Act
        await cut.InvokeAsync(() => Navigation.NavigateTo("/jobs"));
        Clock.Advance(TimeSpan.FromSeconds(1));
        await cut.InvokeAsync(() => { });

        // Assert
        Navigation.Uri.Should().EndWith("/jobs");
    }

    [Fact]
    public async Task Given_A_New_Address_From_Outside_The_Fields_Follow_It()
    {
        // Arrange
        var cut = RenderPage($"?url={Uri.EscapeDataString(Playground.Address)}");

        // Act
        await cut.InvokeAsync(() => Navigation.NavigateTo("/playground"));

        // Assert
        await cut.WaitForAssertionAsync(
            () => cut.Labelled("Address").GetAttribute("value").Should().BeNullOrEmpty());
    }

    [Fact]
    public async Task Given_Another_Request_From_Outside_The_Old_Result_Goes()
    {
        // Arrange
        var cut = await ScrapeAsync(Playground.Result);

        // Act
        await cut.InvokeAsync(() => Navigation.NavigateTo("/playground"));

        // Assert
        await cut.WaitForAssertionAsync(() => cut.FindAll(".scraped").Should().BeEmpty());
        FocusedLast.Should().Be(".bar input");
    }

    [Fact]
    public async Task Given_A_Request_No_Address_Holds_A_New_Scrape_Starts_Empty()
    {
        // Arrange
        var cut = RenderPage();
        await cut.Labelled("Address").InputAsync($"https://anna:{Playground.Secret}@shop.example/");

        // Act
        await cut.InvokeAsync(() => Navigation.NavigateTo("/playground"));

        // Assert
        await cut.WaitForAssertionAsync(
            () => cut.Labelled("Address").GetAttribute("value").Should().BeNullOrEmpty());
    }

    [Fact]
    public async Task Given_Files_Of_Actions_Their_Downloads_Are_Named_After_The_Host()
    {
        // Arrange
        var file = new BlobLink("/files/abc", Clock.GetUtcNow().AddHours(1));
        var result = Playground.Result with
        {
            Actions = new ActionOutputs
            {
                Pdfs = [file],
                Screenshots = [file]
            }
        };
        var host = new Uri(Playground.Address).Host.Replace('.', '-');

        // Act
        var cut = await ScrapeAsync(result);
        await cut.ResultTab("Actions").ClickAsync();
        var names = cut.FindAll("a[download]").Select(link => link.GetAttribute("download"));

        // Assert
        names.Should().Equal($"{host}-screenshot-1", $"{host}-pdf-1.pdf");
    }

    [Fact]
    public async Task Given_A_Change_Of_Tab_And_Back_The_Result_Is_Still_There()
    {
        // Arrange
        var cut = await ScrapeAsync(Playground.Result);

        // Act
        await cut.Button("Search").ClickAsync();
        var searching = cut.FindAll(".scraped").Count;
        await cut.Button("Scrape").ClickAsync();

        // Assert
        searching.Should().Be(0);
        cut.Find(".scraped h2").TextContent.Should().Be(Playground.Title);
    }

    [Fact]
    public async Task Given_A_Page_Left_While_It_Runs_The_Run_Is_Cancelled()
    {
        // Arrange
        await StartScrapeAsync();

        // Act
        await DisposeComponentsAsync();

        // Assert
        await Scraper.Cancelled.WaitAsync(Timeouts.Render, TimeProvider.System, Ct);
    }

    [Fact]
    public async Task Given_A_Megabyte_Of_Html_It_Shows_The_First_Part_And_Offers_The_Rest()
    {
        // Arrange
        var html = string.Concat(Enumerable.Repeat("<p>Zeile</p>\n", 100_000));
        var result = Playground.Result with
        {
            Markdown = null,
            Html = html
        };

        // Act
        var cut = await ScrapeAsync(result, "&formats=html");

        // Assert
        cut.Find("pre").TextContent.Length.Should().BeLessThanOrEqualTo(ShownText.MaxLength);
        cut.Find(".result-text-bar").TextContent.Should().Contain("The first 200 KB of 1.3 MB.");
        cut.HasButton("Download").Should().BeTrue();
        cut.HasButton("Copy").Should().BeFalse();
    }

    [Fact]
    public async Task Given_Html_Of_The_Page_It_Is_Text_And_No_Element()
    {
        // Arrange
        var result = Playground.Result with
        {
            Markdown = "Hallo <img src=x onerror=alert(1)>",
            RawHtml = "</pre><script>alert(1)</script><img src=x onerror=alert(1)>"
        };

        // Act
        var cut = await ScrapeAsync(result, "&formats=markdown,rawHtml");
        await cut.WaitForElementAsync(".result-text-rendered");
        var markdown = cut.FindAll(".scraped img, .scraped script").Count;
        await cut.ResultTab("Raw HTML").ClickAsync();

        // Assert
        markdown.Should().Be(0);
        cut.FindAll(".scraped img, .scraped script").Should().BeEmpty();
        cut.Find("pre").TextContent.Should().Be(result.RawHtml);
        cut.FindAll("pre .code-token[data-kind=tag]").Should().NotBeEmpty();
    }

    [Fact]
    public async Task Given_A_Page_Without_Text_It_Says_So()
    {
        // Arrange
        var result = Playground.Result with
        {
            Markdown = ""
        };

        // Act
        var cut = await ScrapeAsync(result);

        // Assert
        cut.Find(".scraped .empty-state").TextContent.Should().Contain("no readable text");
    }

    [Fact]
    public async Task Given_Several_Formats_Each_Has_A_Tab()
    {
        // Arrange
        var result = Playground.Result with
        {
            Html = "<p>a</p>",
            RawHtml = "<p>a</p>",
            Links = [new("https://a.example/", "A")],
            Images = [new("https://a.example/a.png", null)],
            Screenshot = new BlobLink("/files/abc", Clock.GetUtcNow().AddHours(1))
        };

        // Act
        var cut = await ScrapeAsync(result);

        // Assert
        cut.ResultTabs().Should().Equal("Markdown", "HTML", "Raw HTML", "Links", "Images", "Screenshot");
    }
}
