using System.Buffers.Binary;
using Flint.Features.Fetching;
using Flint.Tests.Features.Fetching.Support;
using Flint.Tests.Testing.Site;

namespace Flint.Tests.Features.Fetching.Browsing;

public class BrowserScreenshotTests(BrowserFixture fixture) : BrowserTestBase(fixture)
{
    private const int Tall = 20_000;

    private const int Highest = 16_384;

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
