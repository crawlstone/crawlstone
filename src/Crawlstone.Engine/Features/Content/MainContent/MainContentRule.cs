namespace Crawlstone.Engine.Features.Content.MainContent;

/// <summary>
/// Decides whether the part a page marks as its content stands for the page.
/// It leans towards keeping, since lost content goes unnoticed and a menu too many is seen.
/// </summary>
public static class MainContentRule
{
    /// <summary>
    /// Fewer characters left mean the stripped body has lost the page.
    /// </summary>
    public const int TooSmall = 100;

    /// <summary>
    /// Characters that count as a sentence or two, such as a line under a logo.
    /// </summary>
    public const int LittleText = 100;

    private const int ProsePerHeadline = 150;

    private const double HeadlinesBeside = 0.25;

    /// <summary>
    /// Trust in a <c>&lt;main&gt;</c> element.
    /// </summary>
    public static readonly MarkTrust Main = new(TextShare: 0.5, ProseBeside: 0.2, UnlinkedBeside: 0.35);

    /// <summary>
    /// Trust in a mark by a name such as <c>content</c>, which may mean any box.
    /// </summary>
    public static readonly MarkTrust Named = new(TextShare: 0.6, ProseBeside: 0.1, UnlinkedBeside: 0.25);

    /// <summary>
    /// Trust in an article, which a card is as well.
    /// </summary>
    public static readonly MarkTrust Articles = new(TextShare: 0.6, ProseBeside: 0.05, UnlinkedBeside: 0.15);

    public static bool TakesBody(int stripped, int body) => stripped < TooSmall && body >= TooSmall;

    /// <summary>
    /// Whether the marked part stands for the page, of which it is a part.
    /// </summary>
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
