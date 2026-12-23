using System.Text.RegularExpressions;
using Flint.Features.Scraping.Requests;

namespace Flint.Features.Compat.Requests;

/// <summary>
/// Names a caller made up, as much of them as may be told or stored: a whole header line in the place of one brings
/// its secret along.
/// </summary>
internal static partial class SentNames
{
    private const string Cut = "…";

    public static string Of(string name)
    {
        var quoted = HeaderRules.Quoted(name);

        return quoted.Length == name.Length
            ? name
            : quoted + Cut;
    }

    /// <summary>The same for each name in a path of the JSON reader: `headers['X.Y: z']` is `headers.X.Y…`.</summary>
    public static string InPath(string path)
    {
        var steps = Steps()
            .Matches(path)
            .Select(ToldOf)
            .ToList();

        // What follows a name that was cut may belong to it
        var end = steps.FindIndex(step => step.EndsWith(Cut, StringComparison.Ordinal));
        var told = end < 0
            ? steps
            : steps[..(end + 1)];

        return string.Concat(told).TrimStart('.');
    }

    private static string ToldOf(Match step) =>
        step.Groups["name"] is { Success: true, Value: var name }
            ? $".{Of(name)}"
            : step.Value;

    // `[0]`, `['X.Y']` up to the last quote, since a name may hold one itself, or `.name`
    [GeneratedRegex(
        @"\G(\[\d+\]|\['(?<name>.*)'\]|\.?(?<name>[^.\[]+))",
        RegexOptions.Singleline | RegexOptions.ExplicitCapture | RegexOptions.CultureInvariant)]
    private static partial Regex Steps();
}
