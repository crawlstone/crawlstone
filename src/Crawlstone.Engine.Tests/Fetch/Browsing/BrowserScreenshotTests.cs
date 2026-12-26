using System.Buffers.Binary;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Requests;
using Crawlstone.Engine.Fetch.Results;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.AspNetCore.Http;
using UglyToad.PdfPig;

namespace Crawlstone.Engine.Tests.Fetch.Browsing;

public class BrowserScreenshotTests(BrowserFixture fixture) : BrowserTestBase(fixture)
{
    private const int Tall = 20_000;

    private const int Highest = 16_384;

    // Long after the page settled, and before Crawlstone gives the font up
    private static readonly TimeSpan LateFont = TimeSpan.FromSeconds(2);

    private const string FontPath = "/own.woff2";

    private static readonly string Font = Path.Combine(
        Repository.Directory, "src/Crawlstone.Ui/wwwroot/fonts/jetbrains-mono-latin.woff2");

    private static readonly ScreenshotSpec FullPage = new(true, null, ImageFormat.Png, null);

    [Fact]
    public async Task Given_A_Viewport_The_Picture_Has_Its_Size()
    {
        // Arrange
        var spec = new ScreenshotSpec(false, null, ImageFormat.Png, new Viewport(800, 600));

        // Act
        var page = await ShootAsync(spec, 3_000);

        // Assert
        page.Warnings.Should().BeEmpty();
        SizeOf(page.Screenshot!).Should().Be((800, 600));
    }

    [Fact]
    public async Task Given_The_Full_Page_What_Loads_On_Sight_Is_In_The_Picture()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(
            "<body style='margin:0'><div style='height:6000px'></div><img src='/late.png' loading=lazy></body>"));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/"), needs => needs with { Screenshot = FullPage }));

        // Assert
        host.Paths.Should().Contain("/late.png");
        SizeOf(page.Screenshot!).Width.Should().Be(1366);
        SizeOf(page.Screenshot!).Height.Should().BeGreaterThan(6000);
    }

    [Fact]
    public async Task Given_A_Page_Whose_Middle_Scrolls_The_Full_Picture_Has_All_Of_It()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(ActionPage.Boxed));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/"), needs => needs with { Screenshot = FullPage }));

        // Assert
        host.Paths.Should().Contain("/late.png");
        page.Warnings.Should().BeEmpty();
        SizeOf(page.Screenshot!).Width.Should().Be(1366);
        SizeOf(page.Screenshot!).Height.Should().BeInRange(3_000, 3_500);
    }

    [Fact]
    public async Task Given_A_Page_With_A_Large_Text_Field_The_Picture_Is_As_High_As_The_Page()
    {
        // Arrange
        var lines = string.Join('\n', Enumerable.Range(0, 500));
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(
            $"<!doctype html><body style='margin:0'><textarea style='width:90vw;height:90vh'>{lines}</textarea></body>"));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/"), needs => needs with { Screenshot = FullPage }));

        // Assert
        SizeOf(page.Screenshot!).Height.Should().Be(768);
    }

    [Fact]
    public async Task Given_An_Endless_Page_The_Picture_Ends_And_Says_So()
    {
        // Act
        var page = await ShootAsync(FullPage, Tall);

        // Assert
        SizeOf(page.Screenshot!).Should().Be((1366, Highest));
        page.Warnings.Should().Equal($"The screenshot shows the first {Highest} of the page's {Tall} pixels.");
    }

    [Fact]
    public async Task Given_A_Page_A_Million_Pixels_Wide_The_Picture_Is_As_Wide_As_The_Viewport()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(
            $"<body style='margin:0'><div style='width:1000000px'>{Pages.Article}</div></body>"));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/"), needs => needs with { Screenshot = FullPage }));

        // Assert
        page.Warnings.Should().BeEmpty();
        SizeOf(page.Screenshot!).Width.Should().Be(1366);
    }

    [Fact]
    public async Task Given_A_Page_That_Grows_After_It_Was_Measured_The_Picture_Ends_And_Says_So()
    {
        // Arrange
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(
            $$"""
            <body style='margin:0'><div id=box style='height:1000px'>{{Pages.Article}}</div><script>
              addEventListener('scroll', () => setTimeout(() => {
                document.querySelector('#box').style.height = '{{Tall}}px';
              }, 150));
            </script></body>
            """));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/"), needs => needs with { Screenshot = FullPage }));

        // Assert
        SizeOf(page.Screenshot!).Should().Be((1366, Highest));
        page.Warnings.Should().Equal($"The screenshot shows the first {Highest} of the page's {Tall} pixels.");
    }

    [Fact]
    public async Task Given_Jpeg_The_Quality_Counts()
    {
        // Act
        var good = await ShootAsync(new ScreenshotSpec(false, 90, ImageFormat.Jpeg, null), 1_000);
        var poor = await ShootAsync(new ScreenshotSpec(false, 10, ImageFormat.Jpeg, null), 1_000);

        // Assert
        good.Screenshot!.Format.Should().Be(ImageFormat.Jpeg);
        good.Screenshot.Content.Should().StartWith([0xFF, 0xD8, 0xFF]);
        poor.Screenshot!.Content.Length.Should().BeLessThan(good.Screenshot.Content.Length);
    }

    [Fact]
    public async Task Given_A_Font_Of_The_Site_The_Picture_Shows_It_And_The_Text_Does_Without()
    {
        // Arrange
        var font = await File.ReadAllBytesAsync(Font, Ct);
        var host = Lettered(SiteAnswers.Bytes(font, "font/woff2"));
        var bare = Lettered(SiteAnswers.Status(404));

        // Act
        await LoadAsync(PageAt(host.Url("/")));
        var pathsOfText = host.Paths;
        var shown = await LoadAsync(PageAt(host.Url("/"), needs => needs with { Screenshot = FullPage }));
        var fallback = await LoadAsync(PageAt(bare.Url("/"), needs => needs with { Screenshot = FullPage }));

        // Assert
        pathsOfText.Should().NotContain(FontPath);
        host.Paths.Should().Contain(FontPath);
        shown.Screenshot!.Content.Should().NotEqual(fallback.Screenshot!.Content);
    }

    [Fact]
    public async Task Given_A_Font_That_Comes_After_The_Page_Is_Quiet_The_Picture_Waits_For_It()
    {
        // Arrange
        var answer = SiteAnswers.Bytes(await File.ReadAllBytesAsync(Font, Ct), "font/woff2");
        var prompt = Lettered(answer);
        var release = new TaskCompletionSource();
        var slow = Lettered(SiteAnswers.Held(release.Task, answer)).Answer("/release", SiteAnswers.Opens(release));

        // Act
        var expected = await LoadAsync(PageAt(prompt.Url("/"), needs => needs with { Screenshot = FullPage }));
        var page = await LoadAsync(PageAt(slow.Url("/"), needs => needs with { Screenshot = FullPage }));

        // Assert
        page.Screenshot!.Content.Should().Equal(expected.Screenshot!.Content);
    }

    [Fact]
    public async Task Given_A_Font_That_Never_Comes_There_Is_A_Picture()
    {
        // Arrange
        var never = new TaskCompletionSource();
        var host = Lettered(SiteAnswers.HeadersOf("font/woff2", never.Task));

        // Act
        var loading = LoadAsync(PageAt(host.Url("/"), needs => needs with { Screenshot = FullPage }));
        var page = await loading.WaitAsync(Timeouts.Fetch, TimeProvider.System, Ct);

        // Assert
        host.Paths.Should().Contain(FontPath);
        page.Screenshot.Should().NotBeNull();
    }

    [Fact]
    public async Task Given_A_Font_That_Never_Comes_The_Pdf_Has_The_Text_In_Another_One()
    {
        // Arrange
        var never = new TaskCompletionSource();
        var host = Site.NewHost()
            .Answer(FontPath, SiteAnswers.HeadersOf("font/woff2", never.Task))
            .Answer("/", SiteAnswers.Html(
                $$"""
                <style>@font-face { font-family: own; src: url({{FontPath}}); font-display: block }
                body { font-family: own, serif }</style><p>Lettered</p>
                """));

        // Act
        var loading = LoadAsync(PageAt(host.Url("/"), needs => needs with { Actions = [new PdfAction()] }));
        var page = await loading.WaitAsync(Timeouts.Fetch, TimeProvider.System, Ct);

        // Assert
        using var pdf = PdfDocument.Open(page.Actions!.Pdfs.Single());
        pdf.GetPage(1).Text.Should().Contain("Lettered");
    }

    [Fact]
    public async Task Given_A_Page_That_Leaves_While_Its_Font_Is_Awaited_There_Is_A_Pdf()
    {
        // Arrange
        var never = new TaskCompletionSource();
        var host = Site.NewHost()
            .Answer(FontPath, SiteAnswers.HeadersOf("font/woff2", never.Task))
            .Answer("/next", SiteAnswers.Html(Pages.Page))
            .Answer("/", SiteAnswers.Html(
                $$"""
                <style>@font-face { font-family: own; src: url({{FontPath}}) } body { font-family: own, serif }</style>
                {{Pages.Article}}<script>setTimeout(() => location = '/next', {{LateFont.TotalMilliseconds}})</script>
                """));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/"), needs => needs with { Actions = [new PdfAction()] }));

        // Assert
        host.Paths.Should().Contain("/next");
        page.Actions!.Pdfs.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_Page_That_Leaves_While_It_Is_Scrolled_The_Next_One_Is_In_The_Picture()
    {
        // Arrange
        var host = Site.NewHost()
            .Answer("/next", SiteAnswers.Html("<body style='margin:0'><div style='height:3000px'>Next</div></body>"))
            .Answer("/", SiteAnswers.Html(
                """
                <body style='margin:0'><div style='height:9000px'>First</div>
                <script>addEventListener('scroll', () => location = '/next', { once: true })</script></body>
                """));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/"), needs => needs with { Screenshot = FullPage }));

        // Assert
        SizeOf(page.Screenshot!).Height.Should().Be(3_000);
    }

    [Fact]
    public async Task Given_A_Font_Inside_The_Network_Nothing_Asks_For_It()
    {
        // Arrange
        var inside = new UriBuilder("http", "127.0.0.1", Site.Port, "/inside.woff2").Uri;
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(
            $$"""
            <style>@font-face { font-family: own; src: url({{inside}}) }
            body { font-family: own }</style>{{Pages.Article}}
            """));

        // Act
        var page = await LoadAsync(PageAt(host.Url("/"), needs => needs with { Screenshot = FullPage }));

        // Assert
        page.Screenshot.Should().NotBeNull();
        Site.Requests.Should().NotContain(request => request.Path == inside.AbsolutePath);
    }

    // A page in letters of its own, which tells the site once it was quiet for a while
    private SiteHost Lettered(RequestDelegate font) =>
        Site.NewHost()
            .Answer(FontPath, font)
            .Answer("/", SiteAnswers.Html(
                $$"""
                <style>@font-face { font-family: own; src: url({{FontPath}}) } body { font-family: own, serif }</style>
                {{Pages.Article}}<script>setTimeout(() => fetch('/release'), {{LateFont.TotalMilliseconds}})</script>
                """));

    private async Task<FetchedPage> ShootAsync(ScreenshotSpec spec, int height)
    {
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(
            $"<body style='margin:0'><div style='height:{height}px'>{Pages.Article}</div></body>"));

        return await LoadAsync(PageAt(host.Url("/"), needs => needs with { Screenshot = spec }));
    }

    // From the first chunk of a PNG
    private static (int Width, int Height) SizeOf(CapturedImage image) =>
        (BinaryPrimitives.ReadInt32BigEndian(image.Content.AsSpan(16)),
            BinaryPrimitives.ReadInt32BigEndian(image.Content.AsSpan(20)));
}
