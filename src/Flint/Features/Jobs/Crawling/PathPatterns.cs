using System.Text.RegularExpressions;
using Flint.Features.Fetching;

namespace Flint.Features.Jobs.Crawling;

/// <summary>
/// The include and exclude patterns of a crawl. They come from a caller, so the engine is the one without backtracking
/// and all matches of a page together have a limit; past it a `RegexMatchTimeoutException` ends the crawl.
/// </summary>
internal sealed class PathPatterns(CrawlRequest request, NetworkClock clock)
{
    public const int MostPatterns = 100;

    public const int LongestPattern = 1_000;

    private static readonly TimeSpan MatchLimit = TimeSpan.FromMilliseconds(250);

    private static readonly TimeSpan PageLimit = TimeSpan.FromSeconds(5);

    private readonly List<Regex> _includes = [.. request.IncludePaths.Select(Create)];

    private readonly List<Regex> _excludes = [.. request.ExcludePaths.Select(Create)];

    private TimeSpan _spent;

    /// <summary>What is wrong with the pattern, or null.</summary>
    public static string? ProblemOf(string? pattern)
    {
        if (string.IsNullOrEmpty(pattern)) return "A pattern can't be empty.";
        if (pattern.Length > LongestPattern) return $"A pattern can have up to {LongestPattern} characters.";

        try
        {
            Create(pattern);
            return null;
        }
        catch (ArgumentException)
        {
            return "This is no regular expression.";
        }
        catch (NotSupportedException)
        {
            return "This expression is too large, or looks ahead, behind or back, which is not supported.";
        }
    }

    /// <summary>Whether the crawl may take the page: no exclude matches, and an include does if there is any.</summary>
    public bool Allow(Uri url)
    {
        if (_includes.Count == 0 && _excludes.Count == 0) return true;

        var texts = TextsOf(url);

        return !_excludes.Any(IsMatch) && (_includes.Count == 0 || _includes.Any(IsMatch));

        bool IsMatch(Regex pattern) => texts.Any(text => Matches(pattern, text));
    }

    // A caller writes `/über-uns`, which a URL holds escaped
    private string[] TextsOf(Uri url)
    {
        var text = request.MatchFullUrl
            ? url.AbsoluteUri
            : url.AbsolutePath;

        return text.Contains('%')
            ? [text, Uri.UnescapeDataString(text)]
            : [text];
    }

    // Again after a timeout, since a busy machine can hold up a harmless match as long
    private bool Matches(Regex pattern, string text)
    {
        while (_spent <= PageLimit)
        {
            var start = clock.Now;

            try
            {
                return pattern.IsMatch(text);
            }
            catch (RegexMatchTimeoutException)
            {
                // The limit of the page decides
            }
            finally
            {
                _spent += clock.Since(start);
            }
        }

        throw new RegexMatchTimeoutException();
    }

    private static Regex Create(string pattern) => new(pattern, RegexOptions.NonBacktracking, MatchLimit);
}
