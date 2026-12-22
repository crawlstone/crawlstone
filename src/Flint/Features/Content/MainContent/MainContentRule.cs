namespace Flint.Features.Content.MainContent;

// When Flint is sure enough to leave the rest out: what is lost is lost without a word, a menu too many is seen
public static class MainContentRule
{
    // Below this the stripped body has lost the page
    public const int TooSmall = 100;

    // A sentence or two beside the content, such as a line under the logo
    public const int LittleProse = 100;

    // `<main>` says it, a name such as `content` may mean any box, and cards are articles as well
    public static readonly MarkTrust Main = new(TextShare: 0.5, ProseBeside: 0.2);

    public static readonly MarkTrust Named = new(TextShare: 0.6, ProseBeside: 0.1);

    public static readonly MarkTrust Articles = new(TextShare: 0.6, ProseBeside: 0.05);

    public static bool TakesBody(int stripped, int body) => stripped < TooSmall && body >= TooSmall;

    /// <summary>Whether the marked part stands for the page, of which it is a part.</summary>
    public static bool Takes(MarkedPart marked, MarkedPart page, MarkTrust trust) =>
        marked.Text > 0
        && marked.Text >= trust.TextShare * page.Text
        && page.Prose - marked.Prose <= Math.Max(LittleProse, trust.ProseBeside * page.Prose);
}
