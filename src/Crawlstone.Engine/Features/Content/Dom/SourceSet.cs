using System.Globalization;

namespace Crawlstone.Engine.Features.Content.Dom;

/// <summary>
/// Reads a <c>srcset</c> as HTML does.
/// </summary>
public static class SourceSet
{
    // An address may hold commas, so only whitespace ends it
    public static IEnumerable<SourceCandidate> Parse(string value)
    {
        var position = 0;

        while (position < value.Length)
        {
            var start = Skip(value, position, c => char.IsWhiteSpace(c) || c == ',');
            var end = Skip(value, start, c => !char.IsWhiteSpace(c));
            var url = value[start..end];
            position = end;
            if (url.Length == 0) continue;

            var descriptor = "";

            if (!url.EndsWith(','))
            {
                position = Skip(value, end, c => c != ',');
                descriptor = value[end..position].Trim();
            }

            yield return new SourceCandidate(url.TrimEnd(','), descriptor);
        }
    }

    public static string? Largest(string value) =>
        Parse(value)
            .OrderByDescending(SizeOf)
            .Select(candidate => candidate.Url)
            .FirstOrDefault();

    // `800w` or `2x`; one without counts as 1x
    private static double SizeOf(SourceCandidate candidate) =>
        candidate.Descriptor.Length > 1
        && double.TryParse(candidate.Descriptor[..^1], CultureInfo.InvariantCulture, out var size)
            ? size
            : 1;

    private static int Skip(string value, int position, Func<char, bool> matches)
    {
        while (position < value.Length && matches(value[position]))
        {
            position++;
        }

        return position;
    }
}
