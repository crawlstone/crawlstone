using System.Text.RegularExpressions;
using Crawlstone.Engine.Jobs.Requests;

namespace Crawlstone.Engine.Jobs.Crawls;

// Patterns are the caller's: no backtracking, and a page's matches share a time limit that ends the crawl
internal sealed class PathPatterns(CrawlRequest request)
{
    public const int MostPatterns = 100;

    public const int LongestPattern = 1_000;

    private static readonly TimeSpan MatchLimit = TimeSpan.FromMilliseconds(250);

    private readonly List<Regex> _includes = [.. request.IncludePaths.Select(Create)];

    private readonly List<Regex> _excludes = [.. request.ExcludePaths.Select(Create)];

    // What is wrong with the pattern, or null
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

    // Whether the crawl may take the page: no exclude matches, and an include does if there is any
    public bool Allow(Uri url, MatchTime time)
    {
        if (_includes.Count == 0 && _excludes.Count == 0) return true;

        var texts = TextsOf(url);
        time.AddAddress();

        return !_excludes.Any(IsMatch) && (_includes.Count == 0 || _includes.Any(IsMatch));

        bool IsMatch(Regex pattern) => texts.Any(text => Matches(pattern, text, time));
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
    private static bool Matches(Regex pattern, string text, MatchTime time)
    {
        while (!time.IsOver)
        {
            var start = time.Now;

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
                time.SpendSince(start);
            }
        }

        throw new RegexMatchTimeoutException();
    }

    private static Regex Create(string pattern) => new(pattern, RegexOptions.NonBacktracking, MatchLimit);
}
