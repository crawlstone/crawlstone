using Crawlstone.Engine.Features.Fetching.Http;

namespace Crawlstone.Engine.Features.Fetching.Judging;

/// <summary>Tells a page from a refusal, a shell and nothing at all (docs/plan/20-fetch-engine.md §3).</summary>
internal static class PageJudge
{
    // Below it an app's shell is more likely than a short page
    private const int ShellText = 200;

    private const int ShellScripts = 5;

    // A frame of navigation and footer around what the script writes has less text
    private const int FrameText = 1_000;

    // The labels of buttons and menus stay below it, a list of items to show does not
    private const int DataText = 500;

    public static PageVerdict Judge(FetchedPage page)
    {
        var isHtml = IsHtml(page);
        var text = isHtml || MediaTypes.IsText(page.ContentType)
            ? PageText.Decode(page.Body, page.DeclaredEncoding)
            : "";

        var outline = HtmlOutline.Read(text);

        if (ReasonOfBlock(page, text, outline) is { } reason) return new PageVerdict(PageState.Blocked, reason);
        if (page.StatusCode is < 200 or >= 300) return PageVerdict.Ok;
        if (page.Body.Length == 0) return new PageVerdict(PageState.Empty, "The site answered without a page");
        if (!isHtml) return PageVerdict.Ok;

        if (!page.IsRendered && IsShell(outline))
            return new PageVerdict(PageState.NeedsScript, "The page is filled by its script");

        if (!page.IsRendered && IsFrame(outline))
            return new PageVerdict(PageState.MayNeedScript, "Most of the page's text is in its script");

        if (!page.IsRendered && outline is { HasPlaceholder: true, RunsScript: true })
            return new PageVerdict(PageState.MayNeedScript, "The main part of the page says next to nothing");

        if (!page.IsRendered && HalfWritten.IsIn(text, outline))
            return new PageVerdict(PageState.MayNeedScript, "Parts of the page are left for its script to write");

        if (outline is { ShownCharacters: 0, HasImage: false })
            return new PageVerdict(PageState.Empty, "The page shows no text and no image");

        if (!page.IsRendered && StillRefreshes(page, outline))
            return new PageVerdict(PageState.Unfinished, "The page refreshes at once");

        return page.IsUnfinished
            ? new PageVerdict(PageState.Unfinished, "The page still waited for its script")
            : PageVerdict.Ok;
    }

    /// <summary>Whether a site that was asked for one page showed the one that asks for consent instead.</summary>
    public static bool IsConsent(Uri asked, FetchedPage page) =>
        IsHtml(page)
        && page.StatusCode is >= 200 and < 300
        && ConsentAddress.IsMarked(page.FinalUrl)
        && !ConsentAddress.IsMarked(asked)
        && (ConsentAddress.LeadsBackTo(asked, page.FinalUrl) || HasLittleText(page));

    // A chapter about consent has more to say
    private static bool HasLittleText(FetchedPage page) =>
        HtmlOutline.Read(PageText.Decode(page.Body, page.DeclaredEncoding)).VisibleCharacters < HtmlScanner.EnoughText;

    /// <summary>Whether the markup of a page has text, whatever the content makes of it.</summary>
    public static bool HasText(FetchedPage page) =>
        IsHtml(page) && HtmlOutline.Read(PageText.Decode(page.Body, page.DeclaredEncoding)).VisibleCharacters > 0;

    // Without a type a browser looks at the content, and markup starts with a tag
    private static bool IsHtml(FetchedPage page) =>
        MediaTypes.Of(page.ContentType) is null
            ? PageText.Decode(page.Body[..Math.Min(page.Body.Length, 512)], page.DeclaredEncoding)
                .TrimStart()
                .StartsWith('<')
            : MediaTypes.IsHtml(page.ContentType);

    private static string? ReasonOfBlock(FetchedPage page, string text, HtmlOutline outline)
    {
        var signatures = BlockSignatures.All;

        var challenger = signatures.FirstOrDefault(signature => signature.HasChallengeHeader(page.Headers));
        if (challenger is not null) return $"Challenge by {challenger.Vendor}";

        // An article about a vendor quotes its markers too, but has more to say than a challenge
        var marked = outline.VisibleCharacters < HtmlScanner.EnoughText
            ? signatures.FirstOrDefault(IsSender)
            : null;

        if (marked is not null) return $"Refused by {marked.Vendor}";
        if (page.StatusCode is not (403 or 429)) return null;

        var hinted = signatures.FirstOrDefault(signature => signature.IsHinted(page.Headers));

        return hinted is null
            ? $"The site answered {page.StatusCode}"
            : $"The site answered {page.StatusCode} through {hinted.Vendor}";

        bool IsSender(BlockSignature signature) =>
            signature.IsChallenge(page.StatusCode, outline.VisibleCharacters, text);
    }

    // Over plain HTTP one refresh is followed, and never one to the page itself; a browser keeps cookies on the way
    private static bool StillRefreshes(FetchedPage page, HtmlOutline outline)
    {
        return LeavesAtOnce(outline.Refresh) || LeavesAtOnce(page.Headers.GetValueOrDefault("refresh"));

        bool LeavesAtOnce(string? content) =>
            content is not null && MetaRefresh.LeavesAtOnce(content, page.FinalUrl, page.FinalUrl);
    }

    private static bool IsFrame(HtmlOutline outline) =>
        outline.VisibleCharacters < FrameText
        && outline.ScriptText > DataText
        && outline.ScriptText > outline.VisibleCharacters;

    private static bool IsShell(HtmlOutline outline) =>
        outline.ShownCharacters < ShellText
        && (outline.HasEmptyRoot
            || outline.AsksForScript
            || outline is { Scripts: > ShellScripts, HasParagraph: false });
}
