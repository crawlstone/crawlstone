namespace Crawlstone.Engine.Features.Content.MainContent;

// When Crawlstone is sure enough to leave the rest out: what is lost is lost without a word, a menu too many is seen
public static class MainContentRule
{
    // Below this the stripped body has lost the page
    public const int TooSmall = 100;

    // A sentence or two beside the content, such as a line under the logo
    public const int LittleText = 100;

    private const int ProsePerHeadline = 150;

    private const double HeadlinesBeside = 0.25;

    // `<main>` says it, a name such as `content` may mean any box, and cards are articles as well
    public static readonly MarkTrust Main = new(TextShare: 0.5, ProseBeside: 0.2, UnlinkedBeside: 0.35);

    public static readonly MarkTrust Named = new(TextShare: 0.6, ProseBeside: 0.1, UnlinkedBeside: 0.25);

    public static readonly MarkTrust Articles = new(TextShare: 0.6, ProseBeside: 0.05, UnlinkedBeside: 0.15);

    public static bool TakesBody(int stripped, int body) => stripped < TooSmall && body >= TooSmall;

    /// <summary>Whether the marked part stands for the page, of which it is a part.</summary>
    public static bool Takes(MarkedPart marked, MarkedPart page, MarkTrust trust) =>
        marked.Text > 0
        && marked.Text >= trust.TextShare * page.Text
        && IsLittle(page.Prose - marked.Prose, trust.ProseBeside * page.Prose)
        && IsLittle(page.Unlinked - marked.Unlinked, trust.UnlinkedBeside * page.Unlinked)
        && (IsArticle(marked) || page.Headlines - marked.Headlines <= HeadlinesBeside * page.Headlines);

    // A front page is headlines, and those beside its `<main>` are news as well; beside an article they are other pages
    private static bool IsArticle(MarkedPart marked) => marked.Prose >= ProsePerHeadline * marked.Headlines;

    private static bool IsLittle(int beside, double allowed) => beside <= Math.Max(LittleText, allowed);
}
