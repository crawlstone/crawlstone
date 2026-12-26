using System.Text.RegularExpressions;
using Crawlstone.Engine.Infrastructure.Http;

namespace Crawlstone.Engine.Features.Compat.Requests;

// Names a caller made up are cut before they are told or stored: a whole header line, secret and all, may be one
internal static partial class SentNames
{
    private const string Cut = "…";

    public static string Of(string name) => CallerNames.Told(name);

    // The same for each name in a path of the JSON reader: `headers['X.Y: z']` is `headers.X.Y…`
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
