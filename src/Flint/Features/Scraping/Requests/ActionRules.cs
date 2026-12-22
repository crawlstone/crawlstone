using Flint.Features.Fetching;

namespace Flint.Features.Scraping.Requests;

/// <summary>What each kind of action may hold.</summary>
internal static class ActionRules
{
    private const int MaxActions = 50;

    private const int MaxWaitMs = 30_000;

    private const int MaxTextLength = 10_000;

    private const int MaxSourceLength = 100_000;

    private const int MaxKeyLength = 50;

    private const int MaxPixels = 100_000;

    private static readonly HashSet<string> PaperFormats =
        new(
            ["A0", "A1", "A2", "A3", "A4", "A5", "A6", "Letter", "Legal", "Tabloid", "Ledger"],
            StringComparer.OrdinalIgnoreCase);

    public static string? ProblemOf(IReadOnlyList<PageAction> actions)
    {
        if (actions.Count > MaxActions) return $"A request can have up to {MaxActions} actions.";
        if (actions.Any(action => action is null)) return "An action can't be null.";

        return actions
            .Select((action, index) => ProblemOf(action) is { } problem ? $"actions[{index}]: {problem}" : null)
            .FirstOrDefault(problem => problem is not null);
    }

    private static string? ProblemOf(PageAction action) =>
        action switch
        {
            WaitAction wait => ProblemOf(wait),

            ClickAction click => RequiredSelectorProblemOf(click.Selector),

            TypeAction { Text: null or { Length: > MaxTextLength } } =>
                $"The text can have up to {MaxTextLength} characters.",

            TypeAction type => SelectorRules.ProblemOf(type.Selector),

            PressAction { Key: null or { Length: 0 or > MaxKeyLength } } => "`press` needs the name of a key.",

            ScrollAction scroll => ProblemOf(scroll),

            ScreenshotAction shot => FormatRules.ProblemOf(shot.Quality, shot.Viewport),

            ScriptAction { Source: null or { Length: 0 or > MaxSourceLength } } =>
                $"A script must have between 1 and {MaxSourceLength} characters.",

            PdfAction pdf => ProblemOf(pdf),

            _ => null
        };

    private static string? ProblemOf(WaitAction wait) =>
        wait switch
        {
            { Milliseconds: null, Selector: null } or { Milliseconds: not null, Selector: not null } =>
                "`wait` needs either `milliseconds` or a `selector`.",
            { Milliseconds: < 0 } => "A wait can't be negative.",
            { Milliseconds: > MaxWaitMs } => $"One wait can take up to {MaxWaitMs / 1_000} seconds.",
            _ => SelectorRules.ProblemOf(wait.Selector)
        };

    private static string? ProblemOf(ScrollAction scroll) =>
        scroll.Amount is { Pixels: < 0 or > MaxPixels }
            ? $"The amount must be between 0 and {MaxPixels} pixels."
            : SelectorRules.ProblemOf(scroll.Selector);

    private static string? ProblemOf(PdfAction pdf) =>
        pdf switch
        {
            { Format: { } format } when !PaperFormats.Contains(format) => "The paper format is not known.",
            { Scale: < 0.1 or > 2 } => "The scale must be between 0.1 and 2.",
            _ => null
        };

    private static string? RequiredSelectorProblemOf(string? selector) =>
        selector is null
            ? "A selector is needed."
            : SelectorRules.ProblemOf(selector);
}
