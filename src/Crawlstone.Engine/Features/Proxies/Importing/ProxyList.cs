using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Features.Proxies.Importing;

/// <summary>
/// A pasted list, a proxy per line, in any of the forms sellers hand out: `host:port`, `host:port:user:password`,
/// `user:password:host:port`, `user:password@host:port` or `host:port@user:password`, also with commas, semicolons or
/// tabs between the fields. Behind `http://`, `https://` or `socks5://` the address follows the last `@`. A line whose
/// login could be the address is refused. Empty lines and those that start with `#` don't count.
/// </summary>
public sealed record ProxyList(IReadOnlyList<ProxyLine> Lines, IReadOnlyList<ProxyLineProblem> Problems)
{
    public const int MaxLines = 10_000;

    public const int MaxLength = 2_000_000;

    /// <summary>More than the longest host, user and password take, even with every letter as its code.</summary>
    public const int MaxLineLength = 2_000;

    /// <summary>Reads the list; `scheme` and `country` are those of lines that name none.</summary>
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

            problem ??= ProxyRules.ProblemsOf(details!).Values.FirstOrDefault();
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
