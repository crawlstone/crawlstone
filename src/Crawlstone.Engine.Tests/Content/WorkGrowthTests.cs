using Crawlstone.Engine.Content.Options;
using Crawlstone.Engine.Content.Pipeline;
using Crawlstone.Engine.Content.Requests;
using Crawlstone.Engine.Content.Results;
using Crawlstone.Engine.Tests.Content.Support;

namespace Crawlstone.Engine.Tests.Content;

// In the processor time of this thread, so a busy machine changes nothing, and alone, or it collects others' garbage
[Collection(nameof(AloneCollection))]
public class WorkGrowthTests : UnitTestBase
{
    // Of a page eight times as large: ten to seventeen as it is, twenty to sixty with a search from each element
    private const double WorkGrowth = 20;

    private const int Larger = 8;

    private const double DepthGrowth = 3;

    // Stands for a megabyte of spaces, which no attribute can hold
    private const string Blank = "{blank}";

    // Enough of them for the main content of a page
    private const string Words =
        "The pump lifts the water of the well up to the tank above the house, which holds enough for a week, and it does so "
        + "quietly, winter and summer, for whoever turns the handle twice a day, and for the garden in between.";

    // Each of these took minutes, some in a library that takes no token: a search from each element through the others
    [Theory]
    [InlineData("", "<iframe src=a></iframe><p>a</p>", 4_000)]
    [InlineData("<video>", "<i></i><b>x</b>", 4_000)]
    [InlineData("<picture>", "<img alt=a>", 5_000)]
    [InlineData("<noscript>", "<", 250_000)]
    [InlineData("<table><tr><td>a</td><td>" + Blank, "<p></p>", 5_000)]
    [InlineData("<ul>", "<li><i>w</i></li>", 5_000)]
    [InlineData("<div class=content>", "<div class='content related'>w</div>", 4_000)]
    [InlineData("<header><div {names}>", "<main>" + Words + "</main><article class=content>w</article>", 4_000)]
    [InlineData("<ol>", "<li><b>1.</b>w</li>", 4_000)]
    [InlineData("", "<a href=/a> w </a>", 4_000)]
    [InlineData("<p>", "<span class=a>w</span><span class=b>W</span>", 4_000)]
    [InlineData("", "<i aria-hidden=true>1</i><i class=sr-only>one</i>", 4_000)]
    [InlineData("", "<font><p>w</p></font>", 4_000)]
    [InlineData("<p>w</p>", "<p aria-hidden=true>w</p>", 4_000)]
    [InlineData("<p>{many}w</p>", "<p aria-hidden=true>w</p>", 4_000)]
    [InlineData("<div hidden id=S:0>", "<template id=B:0></template><!--$-->w", 4_000)]
    public void Given_Eight_Times_The_Page_The_Work_Grows_With_It(string start, string unit, int count)
    {
        // Arrange
        var opening = start
            .Replace(Blank, new string(' ', 1_000_000))
            .Replace("{many}", Repeated("<i></i>", 20_000))
            .Replace("{names}", string.Join(' ', Enumerable.Range(0, 5_000).Select(number => "a" + number)));

        // Act
        var growth = GrowthOf(opening + Repeated(unit, count), opening + Repeated(unit, Larger * count), WorkGrowth);

        // Assert
        growth.Should().BeLessThan(WorkGrowth);
    }

    [Fact]
    public void Given_Eight_Times_The_Attributes_The_Work_Grows_With_Them()
    {
        // Act
        var growth = GrowthOf(PageOf(attributes: 12_500), PageOf(attributes: Larger * 12_500), WorkGrowth);

        // Assert
        growth.Should().BeLessThan(WorkGrowth);

        static string PageOf(int attributes)
        {
            var names = string.Join(' ', Enumerable.Range(0, attributes).Select(number => "a" + number));
            return $"<div {names}>" + Repeated("<p hidden>a</p>", 2_000);
        }
    }

    // The same text, and four times the elements around it: whoever reads it again for each of them takes that much longer
    [Theory]
    [InlineData("<h1><div>", 50)]
    [InlineData("<a href=x><table><td>", 30)]
    [InlineData("<pre><div>", 60)]
    [InlineData("<main>", 120)]
    public void Given_Four_Times_The_Elements_Around_A_Text_It_Takes_Little_More_Work(string start, int levels)
    {
        // Arrange
        var text = new string('w', 500_000);

        // Act
        var growth = GrowthOf(Repeated(start, levels) + text, Repeated(start, 4 * levels) + text, DepthGrowth);

        // Assert
        growth.Should().BeLessThan(DepthGrowth);
    }

    [Theory]
    [InlineData("<pre>a</pre>")]
    [InlineData("<a></a>")]
    [InlineData("<img>")]
    [InlineData("<button>a</button>")]
    [InlineData("<video></video>")]
    public void Given_Many_Elements_Four_Times_As_Deep_They_Take_Little_More_Work(string unit)
    {
        // Arrange
        var units = Repeated(unit, 10_000);

        // Act
        var growth = GrowthOf(Repeated("<div>", 125) + units, Repeated("<div>", 500) + units, DepthGrowth);

        // Assert
        growth.Should().BeLessThan(DepthGrowth);
    }

    private static string Repeated(string unit, int count) => string.Concat(Enumerable.Repeat(unit, count));

    private static PageContent Read(string html) =>
        HtmlContent.Read(
            ContentSources.Html(""),
            html,
            new ContentRequest(new ContentOptions(), ContentSources.CleanedParts),
            new PageBudget(Ct));

    // How many times the work of the first page the second takes; what else the machine does only adds, so the least counts
    private static double GrowthOf(string small, string large, double enough)
    {
        Read(small);
        var first = LeastOf(3, small);
        var growth = double.MaxValue;

        for (var attempt = 0; attempt < 3 && growth >= enough; attempt++)
        {
            growth = Math.Min(growth, LeastOf(1, large) / first);
        }

        return growth;

        static TimeSpan LeastOf(int runs, string html) =>
            Enumerable
                .Range(0, runs)
                .Min(_ => WorkOf(html));
    }

    // Without collecting garbage, whose cost grows with what a large page keeps alive
    private static TimeSpan WorkOf(string html)
    {
        var collected = GC.GetTotalPauseDuration();
        var work = ThreadWork.Of(() => Read(html));

        // A pause is longer than its work on a busy machine, and no work at all would pass any test
        var own = work - (GC.GetTotalPauseDuration() - collected);
        return own > work / 2 ? own : work / 2;
    }
}
