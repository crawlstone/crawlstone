using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Proxies.ValueObjects;

namespace Crawlstone.Engine.Proxies.Imports;

// Behind a scheme the address follows the last @. A line whose login could be the address is refused
/// <summary>
/// A pasted list with one proxy per line: <c>host:port</c>, with <c>user:password</c> before or after it.
/// Fields are split by colons, <c>@</c>, spaces, tabs, commas or semicolons, and a line may start with a scheme.
/// Empty lines and lines that start with <c>#</c> don't count.
/// </summary>
/// <param name="Lines">The lines that hold a proxy.</param>
/// <param name="Problems">The lines that could not be read, and why.</param>
public sealed record ProxyList(IReadOnlyList<ProxyLine> Lines, IReadOnlyList<ProxyLineProblem> Problems)
{
    public const int MaxLines = 10_000;

    public const int MaxLength = 2_000_000;

    /// <summary>
    /// The longest line, more than the longest host, user and password take, even percent encoded.
    /// </summary>
    public const int MaxLineLength = 2_000;

    // One for every line of every list
    private static readonly ProxyDetailsValidator Rules = new();

    /// <summary>
    /// Reads a pasted list.
    /// </summary>
    /// <param name="text">The pasted text.</param>
    /// <param name="scheme">The scheme of lines that name none.</param>
    /// <param name="country">The country of lines that name none.</param>
    /// <returns>The proxies and the problems, line by line.</returns>
    public static ProxyList Parse(string text, ProxyScheme scheme = ProxyScheme.Http, string? country = null)
    {
        if (text.Length > MaxLength) throw TooLong();

        var lines = new List<ProxyLine>();
        var problems = new List<ProxyLineProblem>();
        var number = 0;

        foreach (var raw in text.AsSpan().EnumerateLines())
        {
            number++;
            var line = raw.Trim(" \t\uFEFF");
            if (line.IsEmpty || line[0] == '#') continue;
            if (lines.Count + problems.Count == MaxLines) throw TooLong();

            // Before any pattern reads it, whose work grows with the square of the length
            if (line.Length > MaxLineLength)
                problems.Add(new ProxyLineProblem(number, "A line can have up to 2,000 characters."));
            else
                Read(line.ToString());
        }

        return new ProxyList(lines, problems);

        void Read(string line)
        {
            var (proxy, problem) = ProxyLineParser.Parse(line, scheme);
            var details = proxy is null
                ? null
                : ProxyRules.Normalize(proxy with { Country = country });

            problem ??= Rules.Validate(details!).Errors.FirstOrDefault()?.ErrorMessage;
            if (problem is null)
                lines.Add(new ProxyLine(number, details!));
            else
                problems.Add(new ProxyLineProblem(number, problem));
        }
    }

    private static CrawlstoneException TooLong() =>
        new(new CrawlstoneError(
            ErrorCode.InvalidRequest, $"A list can have up to {MaxLines} proxies. Import it in several parts."));
}
