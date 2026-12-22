using Flint.Features.Content;
using Flint.Tests.Features.Content.Support;

namespace Flint.Tests.Features.Content;

// Work grows with the page and no faster (R5-12): counted in memory where a page would make more of itself, and in the
// processor time of this thread where a search from each element took minutes, so a busy machine changes nothing
public class HostileInputTests : UnitTestBase
{
    private const int Small = 1_000;

    // Four times the page may cost four times as much; what every read costs and the garbage of buffers are the rest
    private const double Growth = 5.5;

    // A search from each element makes it sixteen; the garbage of a large page costs a little more than that of a small
    private const double WorkGrowth = 9;

    private const double DepthGrowth = 2.5;

    private const long Little = 1_500_000_000;

    // Stands for a megabyte of spaces, which no attribute can hold
    private const string Blank = "{blank}";

    [Theory]
    [InlineData("", "<!--x-->a")]
    [InlineData("", "<p>words</p>")]
    [InlineData("<div>", "<span>w </span>")]
    [InlineData("<h2>", "w<br>")]
    [InlineData("<details>", "<i></i> x")]
    [InlineData("<dl><dt>", "<i>w</i> ")]
    [InlineData("<a href=/a>", "<p>w</p>")]
    [InlineData("<ul>", "<li>w</li>")]
    [InlineData("<table><tr><td>a</td><td>", "<p>w</p>v")]
    [InlineData("<table><tr><td>a</td><td><pre>", "w\n")]
    [InlineData("<table>", "<tr><td>a</td><td>b</td></tr>")]
    [InlineData("<pre>", "<span>w</span>\n")]
    [InlineData("", "<b>w</b>")]
    [InlineData("", "<img src=a.png>")]
    [InlineData("", "<img alt='' src=a.png>")]
    [InlineData("", "<noscript>x</noscript>")]
    [InlineData("", "<video src=a></video>")]
    [InlineData("<p>", "*_`[<a ")]
    [InlineData("", "<div>")]
    [InlineData("<ol>", "<ol><li>a</li></ol>")]
    [InlineData("<ol>", "<li><b>1.</b>w</li>")]
    [InlineData("", "<ol><li>")]
    [InlineData("<h4>", "<span>one</span>")]
    [InlineData("<p>", "<code>a\n<i>b</i></code>")]
    [InlineData("<h2>", "<button>a</button>")]
    [InlineData("<ol><li>a</li>", "<ol><li>a</li></ol>")]
    [InlineData("", "<a href=/a> w </a>")]
    [InlineData("", "<span class=a>w</span><span class=b>W</span>")]
    [InlineData("", "<i aria-hidden=true>1</i><i class=sr-only>one</i>")]
    [InlineData("<math>", "<mover><mi>a</mi><mo>^</mo></mover>")]
    [InlineData("", "<math><mover><mo>")]
    [InlineData("<table>", "<tr><th>a</th><td><h2>b</h2></td></tr>")]
    [InlineData("<p>", "a<b_c://_")]
    [InlineData("<pre>", "<code>a\n</code>")]
    [InlineData("<a href=/a><div>", "<img src=a.png alt=a>")]
    [InlineData("<div hidden id=S:0>", "<template id=B:0></template><!--$-->w")]
    [InlineData("<script>$RC(\"B:1\",\"S:0\")</script><div hidden id=S:0>x</div>", "<template id=B:1></template>w")]
    [InlineData("", "<i hidden>a</i><b>b</b>")]
    public void Given_Four_Times_The_Page_Reading_It_Takes_Four_Times_The_Memory(string start, string unit)
    {
        // Act
        var small = AllocatedFor(start + Repeated(unit, Small));
        var large = AllocatedFor(start + Repeated(unit, 4 * Small));

        // Assert
        large.Should().BeLessThan((long)(Growth * small));
    }

    // Each of these took gigabytes: a base repeated in every link, rows padded to the widest, cells cloned down
    [Theory]
    [InlineData("base", 20_000)]
    [InlineData("srcset", 20_000)]
    [InlineData("ragged table", 20_000)]
    [InlineData("row spans", 400)]
    [InlineData("code in a cell", 1_000_000)]
    public void Given_A_Page_That_Would_Make_Gigabytes_Of_Itself_It_Is_Read_In_Little_Memory(string kind, int count)
    {
        // Arrange
        var html = kind switch
        {
            "base" => $"<base href='https://a.test/{new string('b', 60_000)}/'>" + Repeated("<a href=x>w</a>", count),
            "srcset" => $"<base href='https://a.test/{new string('b', 16_000)}/'><img srcset='{Repeated("x 1w, ", count)}'>",
            "ragged table" => $"<table><tr>{Repeated("<td>a", 1_000)}" + Repeated("<tr><td>b", count),
            "row spans" => "<table>" + Repeated($"<tr><td rowspan=1000>{Repeated("<b></b>", 200)}</td>", count),
            _ => "<table><tr><td>a</td><td><pre>" + Repeated("w\n", count)
        };

        // Act
        var allocated = AllocatedFor(html);

        // Assert
        allocated.Should().BeLessThan(Little);
    }

    // Each of these took minutes, some in a library that takes no token: a search from each element through the others
    [Theory]
    [InlineData("", "<iframe src=a></iframe><p>a</p>", 5_000)]
    [InlineData("<video>", "<i></i><b>x</b>", 5_000)]
    [InlineData("<picture>", "<img alt=a>", 10_000)]
    [InlineData("<noscript>", "<", 250_000)]
    [InlineData("<table><tr><td>a</td><td>" + Blank, "<p></p>", 10_000)]
    [InlineData("<ul>", "<li><i>w</i></li>", 10_000)]
    [InlineData("<div class=content>", "<div class='content related'>w</div>", 5_000)]
    [InlineData("<header>", "<main>w</main><article class=content>w</article>", 5_000)]
    [InlineData("<ol>", "<li><b>1.</b>w</li>", 5_000)]
    [InlineData("", "<a href=/a> w </a>", 5_000)]
    [InlineData("<p>", "<span class=a>w</span><span class=b>W</span>", 5_000)]
    [InlineData("", "<i aria-hidden=true>1</i><i class=sr-only>one</i>", 5_000)]
    [InlineData("<div hidden id=S:0>", "<template id=B:0></template><!--$-->w", 5_000)]
    public void Given_Four_Times_The_Page_Reading_It_Takes_Four_Times_The_Work(string start, string unit, int count)
    {
        // Arrange
        var opening = start.Replace(Blank, new string(' ', 1_000_000));

        // Act
        var growth = GrowthOf(opening + Repeated(unit, count), opening + Repeated(unit, 4 * count), WorkGrowth);

        // Assert
        growth.Should().BeLessThan(WorkGrowth);
    }

    [Fact]
    public void Given_Four_Times_The_Attributes_An_Element_Takes_Four_Times_The_Work()
    {
        // Act
        var growth = GrowthOf(PageOf(attributes: 25_000), PageOf(attributes: 100_000), WorkGrowth);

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

    [Fact]
    public void Given_Countless_Late_Parts_Inside_Each_Other_They_Are_Read()
    {
        // Arrange
        var parts = Enumerable
            .Range(0, 50_000)
            .Select(number => $"<div hidden id=S:{number:x}>w <template id=B:{number + 1:x}></template></div>");

        // Act
        var content = Read("<p>a</p><template id=B:0></template>" + string.Concat(parts));

        // Assert
        content.Markdown!.Split('w').Should().HaveCount(50_001);
    }

    [Theory]
    [InlineData("class", "x ", "<pre>a</pre>", 490)]
    [InlineData("class", "x ", "<p hidden>a</p>", 490)]
    [InlineData("class", "x ", "<pre>a</pre>", 500_000)]
    [InlineData("data-lang", "x", "<pre>a</pre>", 5_000_000)]
    public void Given_A_Long_Attribute_Above_Many_Elements_It_Is_Read_Once(
        string name, string value, string unit, int count)
    {
        // Act
        var allocated = AllocatedFor($"<div {name}='{Repeated(value, count)}'>" + Repeated(unit, 15_000));

        // Assert
        allocated.Should().BeLessThan(Little);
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

    // Reads on this thread, whose memory no other test adds to
    private static long AllocatedFor(string html)
    {
        var request = new ContentRequest(new ContentOptions(), ContentSources.CleanedParts);
        var before = GC.GetAllocatedBytesForCurrentThread();
        HtmlContent.Read(ContentSources.Html(""), html, request, new PageBudget(Ct));

        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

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
                .Min(_ => ThreadWork.Of(() => Read(html)));
    }
}
