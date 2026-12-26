using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Crawlstone.Engine.Features.Content.Dom;

namespace Crawlstone.Engine.Features.Content.Cleaning;

/// <summary>
/// Puts the late parts of a React page back in the place of their placeholders.
/// </summary>
public sealed partial class StreamedParts
{
    // A boundary with a fallback stands between these comments
    private const string End = "/$";

    private static readonly string[] Starts = ["$", "$?", "$!", "$~"];

    private readonly Dictionary<string, IElement> _parts;

    // The part by the id of its placeholder
    private readonly Dictionary<string, IElement> _targets = [];

    // Those that go somewhere, and those of them that are not there yet
    private readonly HashSet<IElement> _moving = [];

    private readonly HashSet<IElement> _waiting = [];

    private readonly List<IElement> _skipped = [];

    private readonly Dictionary<INode, IElement> _filled = [];

    public StreamedParts(PageElements elements)
    {
        _parts = elements
            .Where(IsPart)
            .DistinctBy(part => part.Id)
            .ToDictionary(part => part.Id!);
        if (_parts.Count == 0) return;

        foreach (var element in elements)
        {
            if (element.LocalName == "script") ReadCalls(element.TextContent);
            if (element.LocalName == "template") ReadInstruction(element);
        }

        // Without a script that says so, a placeholder and its part have the same number
        var named = _targets.Values.ToHashSet();

        foreach (var placeholder in elements.Where(IsPlaceholder))
        {
            var part = PartId().Replace(placeholder.Id!, "S:");
            if (_parts.TryGetValue(part, out var element) && !named.Contains(element)) Link(placeholder.Id!, part);
        }

        _moving = [.. _targets.Values];
        _waiting = [.. _moving];
    }

    public bool AnyWaits => _waiting.Count > 0;

    /// <summary>
    /// The parts whose placeholder has not come up yet, each once and read as the caller goes on.
    /// </summary>
    public IEnumerable<IElement> TakeLeft()
    {
        // The list grows while its parts are read, one may hold another
        for (var index = 0; index < _skipped.Count; index++)
        {
            if (_waiting.Remove(_skipped[index])) yield return _skipped[index];
        }
    }

    /// <summary>
    /// Whether the element is a part that goes to its placeholder instead.
    /// </summary>
    public bool Skips(IElement element)
    {
        if (!_moving.Contains(element)) return false;

        _skipped.Add(element);
        return true;
    }

    /// <summary>
    /// The part that stands in the place of this placeholder.
    /// </summary>
    public IElement? PartFor(IElement placeholder) => _filled.GetValueOrDefault(placeholder);

    /// <summary>
    /// The children of an element, without what a boundary shows until its part is there.
    /// </summary>
    public IReadOnlyList<INode> ChildrenOf(INode node)
    {
        // One in the head was meant for the body, whose start the page left out
        if (node is IElement { LocalName: "head" }) return [.. node.ChildNodes];

        var children = new List<INode>(node.ChildNodes.Length);
        var ends = 0;

        for (var index = 0; index < node.ChildNodes.Length; index++)
        {
            var child = node.ChildNodes[index];

            if (child is not IElement { LocalName: "template", Id: { } id } || !TryTake(id, out var part))
            {
                children.Add(child);
                continue;
            }

            _filled[child] = part;
            children.Add(child);
            if (!IsBoundary(id) || ends < 0) continue;

            // The fallback goes, unless something took the comments that end it out of the page
            ends = EndOf(node.ChildNodes, index);
            if (ends > 0) index = ends;
        }

        return children;
    }

    private static int EndOf(INodeList nodes, int start)
    {
        var level = 1;

        for (var index = start + 1; index < nodes.Length; index++)
        {
            level += LevelOf(nodes[index]);
            if (level == 0) return index;
        }

        return -1;
    }

    // Each once: two placeholders, or one inside its own part, can't make more of a page than it is
    private bool TryTake(string id, out IElement part) =>
        _targets.TryGetValue(id, out part!) && _waiting.Remove(part);

    private static int LevelOf(INode node) =>
        node switch
        {
            IComment { Data: End } => -1,
            IComment comment when Starts.Contains(comment.Data) => 1,
            _ => 0
        };

    private void ReadCalls(string script)
    {
        foreach (Match call in Call().Matches(script))
        {
            var (first, second) = (call.Groups[2].Value, call.Groups[3].Value);

            // `$RC("B:0","S:1")` fills a boundary, `$RS("S:1","P:1")` a gap in one
            if (call.Groups[1].Value == "S")
                Link(second, first);
            else
                Link(first, second);
        }
    }

    // The same as a template, where a page allows no inline script
    private void ReadInstruction(IElement template)
    {
        var target = template.GetAttribute("data-bid") ?? template.GetAttribute("data-pid");
        if (target is not null && template.GetAttribute("data-sid") is { } part) Link(target, part);
    }

    private void Link(string placeholder, string part)
    {
        if (_parts.TryGetValue(part, out var element)) _targets.TryAdd(placeholder, element);
    }

    // The part of a table hides the table around it
    private static bool IsPart(IElement element) =>
        element.LocalName is not ("html" or "body")
        && element.Id is { } id
        && PartName().IsMatch(id)
        && (element.HasAttribute("hidden")
            || element.ParentElement?.HasAttribute("hidden") is true
            || element.ParentElement?.ParentElement?.HasAttribute("hidden") is true
            || element.LocalName == "svg");

    private static bool IsPlaceholder(IElement element) =>
        element is { LocalName: "template", Id: { } id } && PartId().IsMatch(id);

    private static bool IsBoundary(string id) => id.Contains("B:", StringComparison.Ordinal);

    [GeneratedRegex("\\$R([CRS])\\(\"([^\"]{1,100})\",\"([^\"]{1,100})\"")]
    private static partial Regex Call();

    [GeneratedRegex("S:[0-9a-f]{1,8}$")]
    private static partial Regex PartName();

    [GeneratedRegex("[BP]:(?=[0-9a-f]{1,8}$)")]
    private static partial Regex PartId();
}
