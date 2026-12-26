using System.Globalization;
using System.Text;
using Crawlstone.Engine.Fetch;
using Crawlstone.Engine.Fetch.Actions;
using Crawlstone.Engine.Fetch.Chrome;
using Crawlstone.Engine.Fetch.Outbound;
using Crawlstone.Engine.Fetch.Visits;
using Crawlstone.Engine.Tests.Fetch.Support;
using Crawlstone.Engine.Tests.Testing.Site;
using Microsoft.Playwright;
using UglyToad.PdfPig;

namespace Crawlstone.Engine.Tests.Fetch.Actions;

public class PagePrinterTests(BrowserFixture fixture) : BrowserTestBase(fixture)
{
    private const int Megabyte = 1024 * 1024;

    // Noise, which no PDF makes smaller: some 3 MB
    private const string LargePage =
        """
        <canvas id="noise" width="1000" height="1000"></canvas>
        <script>
          const context = document.getElementById('noise').getContext('2d');
          const image = context.createImageData(1000, 1000);
          for (let at = 0; at < image.data.length; at += 65536) crypto.getRandomValues(image.data.subarray(at, at + 65536));
          for (let at = 3; at < image.data.length; at += 4) image.data[at] = 255;
          context.putImageData(image, 0, 0);
        </script>
        """;

    [Fact]
    public async Task Given_More_Than_Allowed_Only_The_First_Pieces_Leave_Chrome()
    {
        // Arrange
        using var lease = await Pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct);
        var session = await OpenAsync(lease, LargePage);
        var printer = PrinterOf(session);

        // Act
        var whole = await printer.PrintAsync(new PdfAction(), 20 * Megabyte);
        var before = session.Total;
        var none = await printer.PrintAsync(new PdfAction(), Megabyte);

        // Assert
        none.Should().BeNull();
        whole!.Length.Should().BeGreaterThan(5 * Megabyte / 2);
        (session.Total - before).Should().BeLessThan(2 * Megabyte);
    }

    [Theory]
    [InlineData(null, false, 612, 792)]
    [InlineData("a4", false, 595, 842)]
    [InlineData("A4", true, 842, 595)]
    [InlineData("Ledger", false, 1224, 792)]
    public async Task Given_A_Paper_The_Pages_Have_Its_Size(string? format, bool isLandscape, int width, int height)
    {
        // Arrange
        using var lease = await Pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct);
        var printer = PrinterOf(await OpenAsync(lease, Pages.Page));

        // Act
        var pdf = await printer.PrintAsync(new PdfAction { Format = format, Landscape = isLandscape }, Megabyte);

        // Assert
        var box = Encoding.Latin1.GetString(pdf!).Split("/MediaBox [")[1].Split(']')[0];
        var sides = box.Split(' ').Select(side => double.Parse(side, CultureInfo.InvariantCulture)).ToList();
        sides[2].Should().BeApproximately(width, 1.5);
        sides[3].Should().BeApproximately(height, 1.5);
    }

    [Fact]
    public async Task Given_A_Page_That_Leaves_While_It_Is_Printed_The_Next_One_Is()
    {
        // Arrange
        var next = Site.NewHost().Answer("/", SiteAnswers.Html(Pages.Page));
        var lines = string.Concat(Enumerable.Repeat("<p>A line that takes its time</p>", 3_000));
        var leaving = $"{lines}<script>onload = () => setTimeout(() => location = '{next.Url("/")}', 100)</script>";
        using var lease = await Pool.LeaseAsync(Egress.Direct, new BrowserNewContextOptions(), Ct);
        var printer = PrinterOf(await OpenAsync(lease, leaving));

        // Act
        var pdf = await printer.PrintAsync(new PdfAction(), Megabyte);

        // Assert
        using var document = PdfDocument.Open(pdf!);
        document.NumberOfPages.Should().BeLessThan(10);
    }

    private static PagePrinter PrinterOf(ICDPSession session)
    {
        var patience = new PagePatience(Timeouts.Fetch, new NetworkClock(TimeProvider.System));

        return new PagePrinter(new PageScripts(session, patience), session);
    }

    private async Task<MeasuredSession> OpenAsync(BrowserLease lease, string html)
    {
        var host = Site.NewHost().Answer("/", SiteAnswers.Html(html));
        var page = await lease.Context.NewPageAsync();
        await page.GotoAsync(host.Url("/").AbsoluteUri);

        return new MeasuredSession(await lease.Context.NewCDPSessionAsync(page));
    }
}
