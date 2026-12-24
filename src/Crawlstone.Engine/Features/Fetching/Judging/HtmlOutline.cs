namespace Crawlstone.Engine.Features.Fetching.Judging;

/// <summary>What the judge needs to know of a page's markup.</summary>
internal sealed record HtmlOutline
{
    // Runs of white space count once; counting stops once HtmlScanner.EnoughText is shown
    public int VisibleCharacters { get; init; }

    // Without what `hidden` keeps out of the content, such as dialogs beside an app that is not there yet
    public int ShownCharacters { get; init; }

    public int Scripts { get; init; }

    // Characters of text in the scripts that stand in the page itself
    public int ScriptText { get; init; }

    public bool RunsScript { get; init; }

    // Its `main` says at most a sentence, as the place of what a script brings
    public bool HasPlaceholder { get; init; }

    public bool HasImage { get; init; }

    public bool HasParagraph { get; init; }

    // An element a script fills, still empty
    public bool HasEmptyRoot { get; init; }

    public bool AsksForScript { get; init; }

    // The content of the first `meta http-equiv=refresh`
    public string? Refresh { get; init; }

    public static HtmlOutline Read(string html, int enough = HtmlScanner.EnoughText) =>
        new HtmlScanner(html, enough).Read();
}
