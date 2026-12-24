namespace Crawlstone.Engine.Features.Fetching.Robots;

/// <summary>An allow or disallow line. `*` stands for any run of characters, a trailing `$` for the end.</summary>
internal sealed record RobotsRule(bool Allows, string Pattern)
{
    // Without a regular expression, which a hostile pattern would send into backtracking
    public bool Matches(string path)
    {
        var isAnchored = Pattern.EndsWith('$');
        var parts = (isAnchored ? Pattern[..^1] : Pattern).Split('*');
        if (!path.StartsWith(parts[0], StringComparison.Ordinal)) return false;

        var position = parts[0].Length;

        for (var index = 1; index < parts.Length; index++)
        {
            var part = parts[index];

            // The last part of an anchored pattern has to stand at the end, not at its first place
            if (isAnchored && index == parts.Length - 1)
                return path.Length - part.Length >= position && path.EndsWith(part, StringComparison.Ordinal);

            var found = path.IndexOf(part, position, StringComparison.Ordinal);
            if (found < 0) return false;

            position = found + part.Length;
        }

        return !isAnchored || position == path.Length;
    }
}
