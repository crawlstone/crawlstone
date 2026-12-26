using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Fetching;
using FluentValidation;

namespace Crawlstone.Playground.Drafts;

/// <summary>
/// One action as its fields stand on the page; a kind reads only those it has.
/// </summary>
public sealed class ActionDraft(ActionKind kind)
{
    private const string DefaultWait = "1000";

    /// <summary>
    /// What the action does.
    /// </summary>
    public ActionKind Kind { get; } = kind;

    /// <summary>
    /// CSS selector of what to wait for, click, type into or scroll; empty types or scrolls without one.
    /// </summary>
    public string Selector { get; set; } = "";

    /// <summary>
    /// The typed text, a script's source or the name of a key.
    /// </summary>
    public string Text { get; set; } = "";

    /// <summary>
    /// How long a wait takes, in milliseconds, as typed.
    /// </summary>
    public string Milliseconds { get; set; } = DefaultWait;

    /// <summary>
    /// Which way a scroll goes.
    /// </summary>
    public ScrollDirection Direction { get; set; } = ScrollDirection.Down;

    /// <summary>
    /// Whether a click hits every match, a screenshot is full page, a scroll goes to the end or a PDF is landscape.
    /// </summary>
    public bool Whole { get; set; }

    /// <summary>
    /// The action as asked for; a valid draft has all it needs.
    /// </summary>
    public PageAction Read() =>
        Kind switch
        {
            ActionKind.Wait => new WaitAction
            {
                Milliseconds = DraftText.NumberOf(Milliseconds)
            },
            ActionKind.WaitFor => new WaitAction
            {
                Selector = Selector
            },
            ActionKind.Click => new ClickAction
            {
                Selector = Selector,
                All = Whole
            },
            ActionKind.Type => new TypeAction
            {
                Text = Text,
                Selector = DraftText.OrNull(Selector)
            },
            ActionKind.Press => new PressAction
            {
                Key = Text
            },
            ActionKind.Scroll => new ScrollAction
            {
                Direction = Direction,
                Amount = Whole ? new ScrollAmount(ScrollUnit.Max) : null,
                Selector = DraftText.OrNull(Selector)
            },
            ActionKind.Screenshot => new ScreenshotAction
            {
                FullPage = Whole
            },
            ActionKind.Script => new ScriptAction
            {
                Source = Text
            },
            ActionKind.Pdf => new PdfAction
            {
                Landscape = Whole
            },
            _ => new ScrapeAction()
        };

    /// <summary>
    /// The action for an address, which others see: no typed text and no script, as in the log.
    /// </summary>
    public PageAction WithoutSecrets() =>
        Read() switch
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

    /// <summary>
    /// The draft of an action, or <c>null</c> for one the page has no fields for.
    /// </summary>
    public static ActionDraft? Of(PageAction action) =>
        action switch
        {
            WaitAction { Selector: { } selector } => new(ActionKind.WaitFor)
            {
                Selector = selector
            },
            WaitAction wait => new(ActionKind.Wait)
            {
                Milliseconds = wait.Milliseconds is { } milliseconds ? DraftText.Written(milliseconds) : ""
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
}

// What an action lacks, told for the action as a whole: it shows one message
internal sealed class ActionDraftValidator : AbstractValidator<ActionDraft>
{
    public ActionDraftValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(action => action)
            .Must(action => DraftText.OrNull(action.Milliseconds) is not null)
            .WithMessage("Enter how long to wait.")
            .Must(action => DraftText.NumberOf(action.Milliseconds) is not null)
            .WithMessage("Enter a whole number.")
            .When(action => action.Kind == ActionKind.Wait);

        Needs(ActionKind.WaitFor, action => action.Selector, "Enter the selector to wait for.");
        Needs(ActionKind.Click, action => action.Selector, "Enter the selector of what to click.");
        Needs(ActionKind.Type, action => action.Text, "Enter the text to type.");
        Needs(ActionKind.Press, action => action.Text, "Enter the name of a key, such as Enter.");
        Needs(ActionKind.Script, action => action.Text, "Enter the script to run.");
    }

    private void Needs(ActionKind kind, Func<ActionDraft, string> textOf, string message) =>
        RuleFor(action => action)
            .Must(action => DraftText.OrNull(textOf(action)) is not null)
            .WithMessage(message)
            .When(action => action.Kind == kind);
}
