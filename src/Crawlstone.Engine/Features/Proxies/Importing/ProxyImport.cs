namespace Crawlstone.Engine.Features.Proxies.Importing;

/// <summary>
/// A list of lines compared with the existing proxies.
/// </summary>
/// <param name="New">The lines that add a proxy.</param>
/// <param name="Problems">The lines that add none, by line number, and why.</param>
public sealed record ProxyImport(IReadOnlyList<ProxyLine> New, IReadOnlyList<ProxyLineProblem> Problems)
{
    /// <summary>
    /// Compares a list with the existing proxies.
    /// </summary>
    /// <param name="list">The parsed list.</param>
    /// <param name="known">The <see cref="ProxyDetails.Key"/> of each existing proxy.</param>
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
