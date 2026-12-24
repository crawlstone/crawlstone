using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Fetching;

namespace Crawlstone.Features.Playground.Drafts;

/// <summary>One action as its fields stand on the page; a kind reads only those it has.</summary>
public sealed class ActionDraft(ActionKind kind)
{
    private const string DefaultWait = "1000";

    public ActionKind Kind { get; } = kind;

    public string Selector { get; set; } = "";

    // Typed text, a script's source or the name of a key
    public string Text { get; set; } = "";

    public string Milliseconds { get; set; } = DefaultWait;

    public ScrollDirection Direction { get; set; } = ScrollDirection.Down;

    // Every match of a click's selector, a whole page's screenshot, a scroll to the end, a PDF in landscape
    public bool Whole { get; set; }

    /// <summary>The action as asked for, what is missing in it noted under `field`.</summary>
    public PageAction Read(DraftProblems problems, string field) =>
        Kind switch
        {
            ActionKind.Wait => new WaitAction
            {
                Milliseconds = ReadWait(problems, field)
            },
            ActionKind.WaitFor => new WaitAction
            {
                Selector = problems.Text(field, Selector, "Enter the selector to wait for.")
            },
            ActionKind.Click => new ClickAction
            {
                Selector = problems.Text(field, Selector, "Enter the selector of what to click."),
                All = Whole
            },
            ActionKind.Type => new TypeAction
            {
                Text = problems.Text(field, Text, "Enter the text to type."),
                Selector = OrNull(Selector)
            },
            ActionKind.Press => new PressAction
            {
                Key = problems.Text(field, Text, "Enter the name of a key, such as Enter.")
            },
            ActionKind.Scroll => new ScrollAction
            {
                Direction = Direction,
                Amount = Whole ? new ScrollAmount(ScrollUnit.Max) : null,
                Selector = OrNull(Selector)
            },
            ActionKind.Screenshot => new ScreenshotAction
            {
                FullPage = Whole
            },
            ActionKind.Script => new ScriptAction
            {
                Source = problems.Text(field, Text, "Enter the script to run.")
            },
            ActionKind.Pdf => new PdfAction
            {
                Landscape = Whole
            },
            _ => new ScrapeAction()
        };

    /// <summary>The action for an address, which others see: no typed text and no script, as in the log.</summary>
    public PageAction WithoutSecrets() =>
        Read(new DraftProblems(), "") switch
        {
            TypeAction type => type with
            {
                Text = ""
            },
            ScriptAction script => script with
            {
                Source = ""
            },
            var action => action
        };

    /// <summary>Null for what the page has no fields for.</summary>
    public static ActionDraft? Of(PageAction action) =>
        action switch
        {
            WaitAction { Selector: { } selector } => new(ActionKind.WaitFor)
            {
                Selector = selector
            },
            WaitAction wait => new(ActionKind.Wait)
            {
                Milliseconds = wait.Milliseconds is { } milliseconds ? DraftProblems.Written(milliseconds) : ""
            },
            ClickAction click => new(ActionKind.Click)
            {
                Selector = click.Selector,
                Whole = click.All
            },
            TypeAction type => new(ActionKind.Type)
            {
                Text = type.Text,
                Selector = type.Selector ?? ""
            },
            PressAction press => new(ActionKind.Press)
            {
                Text = press.Key
            },
            ScrollAction scroll => new(ActionKind.Scroll)
            {
                Direction = scroll.Direction,
                Whole = scroll.Amount is { Unit: ScrollUnit.Max },
                Selector = scroll.Selector ?? ""
            },
            ScreenshotAction shot => new(ActionKind.Screenshot)
            {
                Whole = shot.FullPage
            },
            ScriptAction script => new(ActionKind.Script)
            {
                Text = script.Source
            },
            PdfAction pdf => new(ActionKind.Pdf)
            {
                Whole = pdf.Landscape
            },
            ScrapeAction => new(ActionKind.Scrape),
            _ => null
        };

    private int? ReadWait(DraftProblems problems, string field)
    {
        problems.Text(field, Milliseconds, "Enter how long to wait.");

        return problems.Number(field, Milliseconds);
    }

    private static string? OrNull(string text) =>
        string.IsNullOrWhiteSpace(text)
            ? null
            : text.Trim();
}
