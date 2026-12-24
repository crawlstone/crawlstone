using System.Text.RegularExpressions;

namespace Crawlstone.Engine.Features.Extraction.Schemas;

/// <summary>The patterns of a caller, each of which may take only so long.</summary>
internal sealed class SchemaPatterns
{
    public const int MaxLength = 1_000;

    private static readonly TimeSpan LongestMatch = TimeSpan.FromMilliseconds(100);

    private readonly Dictionary<string, Regex> _patterns = new(StringComparer.Ordinal);

    public static Regex Create(string pattern) =>
        new(EcmaPattern.ToDotNet(pattern), RegexOptions.CultureInvariant, LongestMatch);

    public bool IsMatch(string text, string pattern)
    {
        if (!_patterns.TryGetValue(pattern, out var regex))
            _patterns[pattern] = regex = Create(pattern);

        return regex.IsMatch(text);
    }
}
