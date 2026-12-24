using System.Globalization;
using System.Text.RegularExpressions;
using Crawlstone.Engine.Features;
using Crawlstone.Features.Playground.Drafts;

namespace Crawlstone.Features.Playground.Pages;

/// <summary>Words a message of the API the way the page names things: `actions[1] (click)` is step 2, click.</summary>
internal static partial class StepWords
{
    public static string Of(string message)
    {
        var named = Step().Replace(message, NameOf);

        return Quoted().Replace(named, "“$1”");
    }

    private static string NameOf(Match step)
    {
        var number = int.Parse(step.Groups["index"].ValueSpan, CultureInfo.InvariantCulture) + 1;
        var selector = step.Groups["selector"];
        var kind = KindOf(step.Groups["type"].Value, selector.Success);

        var name = kind is null
            ? $"step {number}"
            : $"step {number}, {PlaygroundWords.Of(kind.Value)}";

        var shown = step.Index == 0
            ? $"S{name[1..]}"
            : name;

        return selector.Success
            ? $"{shown} (“{selector.Value}”)"
            : shown;
    }

    private static ActionKind? KindOf(string type, bool hasSelector) =>
        type switch
        {
            "wait" when hasSelector => ActionKind.WaitFor,
            _ when Enum.TryParse<ActionKind>(type, ignoreCase: true, out var kind) => kind,
            _ => null
        };

    [GeneratedRegex(@"actions\[(?<index>\d{1,3})\](?: \((?<type>[a-z]+)(?: `(?<selector>[^`]*)`)?\))?")]
    private static partial Regex Step();

    [GeneratedRegex("`([^`]+)`")]
    private static partial Regex Quoted();
}
