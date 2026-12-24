namespace Crawlstone.Engine.Features.Proxies.Importing;

/// <summary>A list held against the proxies there are: what it adds and what is wrong with the other lines.</summary>
public sealed record ProxyImport(IReadOnlyList<ProxyLine> New, IReadOnlyList<ProxyLineProblem> Problems)
{
    public static ProxyImport Of(ProxyList list, IReadOnlySet<string> known)
    {
        var added = new List<ProxyLine>();
        var problems = list.Problems.ToList();
        var lineOf = new Dictionary<string, int>();

        foreach (var line in list.Lines)
        {
            var key = line.Proxy.Key;

            if (known.Contains(key))
                problems.Add(new ProxyLineProblem(line.Number, "This proxy is there already."));
            else if (!lineOf.TryAdd(key, line.Number))
                problems.Add(new ProxyLineProblem(line.Number, $"This proxy is in line {lineOf[key]} already."));
            else
                added.Add(line);
        }

        return new ProxyImport(added, [.. problems.OrderBy(problem => problem.Number)]);
    }
}
