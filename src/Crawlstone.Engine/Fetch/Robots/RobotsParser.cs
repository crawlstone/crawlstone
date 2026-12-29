using System.Globalization;

namespace Crawlstone.Engine.Fetch.Robots;

// Reads one agent and * only, so a file with thousands of agents and rules takes no more room than its text
internal sealed class RobotsParser(string agent)
{
    private const string EveryAgent = "*";

    private const double LongestDelay = 30;

    private readonly RobotsGroup _own = new();

    private readonly RobotsGroup _every = new();

    private readonly List<string> _sitemaps = [];

    // The groups the current `user-agent` lines open, as far as they matter here
    private readonly HashSet<RobotsGroup> _open = [];

    private bool _hasRules;

    public RobotsFile Parse(string content)
    {
        foreach (var line in content.TrimStart('\uFEFF').AsSpan().EnumerateLines())
        {
            ReadLine(line);
        }

        var group = _own.IsNamed
            ? _own
            : _every;

        return new RobotsFile(group.Rules, _sitemaps, group.CrawlDelay);
    }

    private void ReadLine(ReadOnlySpan<char> line)
    {
        var comment = line.IndexOf('#');
        if (comment >= 0) line = line[..comment];

        var colon = line.IndexOf(':');
        if (colon < 0) return;

        var value = line[(colon + 1)..].Trim().ToString();

        switch (line[..colon].Trim().ToString().ToLowerInvariant())
        {
            case "user-agent":
                OpenGroup(value);
                break;
            case "allow":
                AddRule(allows: true, value);
                break;
            case "disallow":
                AddRule(allows: false, value);
                break;
            case "crawl-delay":
                SetDelay(value);
                break;
            case "sitemap":
                _sitemaps.Add(value);
                break;
        }
    }

    // Consecutive lines share a group, the first after a rule starts a new one
    private void OpenGroup(string name)
    {
        if (_hasRules) _open.Clear();

        _hasRules = false;
        if (GroupOf(name) is not { } group) return;

        group.IsNamed = true;
        _open.Add(group);
    }

    // Many files add a version to the token, as in `CrawlstoneBot/1.0`
    private RobotsGroup? GroupOf(string name)
    {
        var end = name.AsSpan().IndexOfAny("/ \t");
        var token = end < 0
            ? name
            : name[..end];

        if (token == EveryAgent) return _every;

        return token.Equals(agent, StringComparison.OrdinalIgnoreCase)
            ? _own
            : null;
    }

    private void AddRule(bool allows, string pattern)
    {
        _hasRules = true;
        if (pattern.Length == 0) return;

        var rule = new RobotsRule(allows, RobotsPaths.OfPattern(pattern));

        foreach (var group in _open)
        {
            group.Rules.Add(rule);
        }
    }

    // Outside the RFC, so it ends no list of agents; the longest one counts, up to half a minute
    private void SetDelay(string value)
    {
        var isNumber = double.TryParse(
            value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var seconds);

        // `NaN` and `-Infinity` are numbers to .NET, but no time
        if (!isNumber || double.IsNaN(seconds) || seconds < 0) return;

        var delay = TimeSpan.FromSeconds(Math.Min(seconds, LongestDelay));

        foreach (var group in _open.Where(group => delay > group.CrawlDelay))
        {
            group.CrawlDelay = delay;
        }
    }
}
