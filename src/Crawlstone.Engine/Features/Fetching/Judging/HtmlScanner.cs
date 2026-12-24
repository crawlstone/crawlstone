using System.Net;
using System.Text.RegularExpressions;

namespace Crawlstone.Engine.Features.Fetching.Judging;

/// <summary>
/// Walks markup once from start to end without building a tree, so a hostile page of a million nested tags costs no
/// more than any other of its size.
/// </summary>
internal sealed partial class HtmlScanner(string html, int enough)
{
    /// <summary>As much visible text as any rule asks about.</summary>
    public const int EnoughText = 2_000;

    private static readonly HashSet<string> AppRoots = new(["root", "app", "__next", "__nuxt"], StringComparer.Ordinal);

    // Their content is no visible text of the page
    private static readonly HashSet<string> HiddenElements =
        new(
            ["script", "style", "title", "template", "noscript", "textarea", "iframe", "svg", "noembed", "noframes"],
            StringComparer.Ordinal);

    private readonly HiddenText _hidden = new();

    private readonly MainPart _main = new(MainTag().IsMatch(html));

    private int _position;

    private int _visible;

    private int _scripts;

    private int _scriptText;

    private bool _hasImage;

    private bool _hasSpace;

    private bool _runsScript;

    private bool _hasParagraph;

    private bool _hasEmptyRoot;

    private bool _asksForScript;

    private string? _refresh;

    public HtmlOutline Read()
    {
        while (_position < html.Length && !(_visible - _hidden.LengthAt(_visible) >= enough && _main.IsDecided))
        {
            if (IsMarkup())
                ReadMarkup();
            else
                ReadText();
        }

        return new HtmlOutline
        {
            Scripts = _scripts,
            Refresh = _refresh,
            ScriptText = _scriptText,
            HasImage = _hasImage,
            RunsScript = _runsScript,
            HasParagraph = _hasParagraph,
            HasPlaceholder = _main.IsPlaceholder(_visible),
            HasEmptyRoot = _hasEmptyRoot,
            AsksForScript = _asksForScript,
            VisibleCharacters = _visible,
            ShownCharacters = _hidden.ShownOf(_visible)
        };
    }

    // A `<` before anything else is text, as in `1 < 2`
    private bool IsMarkup() =>
        html[_position] == '<'
        && _position + 1 < html.Length
        && (char.IsAsciiLetter(html[_position + 1]) || html[_position + 1] is '/' or '!' or '?');

    private void ReadText()
    {
        var end = html.IndexOf('<', _position + 1);
        if (end < 0) end = html.Length;

        CountText(WebUtility.HtmlDecode(html[_position..end]));
        _position = end;
    }

    private void CountText(string text)
    {
        var before = _visible;

        foreach (var character in text)
        {
            if (char.IsWhiteSpace(character))
            {
                _hasSpace = _visible > 0;
                continue;
            }

            _visible += _hasSpace ? 2 : 1;
            _hasSpace = false;
        }

        if (!_hidden.IsOpen) _main.Count(_visible - before);
    }

    private void ReadMarkup()
    {
        if (html.AsSpan(_position).StartsWith("<!--"))
        {
            _position = EndOf("-->", _position + 4);
            return;
        }

        var start = _position + 1;
        _position = EndOfTag(start);
        if (char.IsAsciiLetter(html[start])) ReadElement(html[start.._position]);
        else if (html[start] == '/') ReadEnd(NameOf(html[(start + 1).._position]));
    }

    private void ReadEnd(string name)
    {
        if (_hidden.IsOpen)
            _hidden.Leave(name, _visible);
        else
            _main.Leave(name);
    }

    // React streams a late part as `<div hidden id="S:0">`, which the content puts in its place
    private static bool IsHidden(string tag) =>
        tag.Contains("hidden", StringComparison.OrdinalIgnoreCase)
        && HiddenAttribute().IsMatch(QuotedValue().Replace(tag, "=\"\""))
        && !StreamedPart().IsMatch(AttributeOf(tag, "id") ?? "");

    private void ReadElement(string tag)
    {
        var name = NameOf(tag);
        if (name == "p") _hasParagraph = true;
        if (name == "script") _scripts++;
        if (name == "script" && IsRunning(tag)) _runsScript = true;
        if (name == "meta") ReadMeta(tag);
        if (name is "img" or "svg" or "picture" or "video" or "canvas") _hasImage = true;
        if (IsAppRoot(name, tag) && IsEmptyFrom(_position)) _hasEmptyRoot = true;
        if (!HiddenElements.Contains(name)) _hidden.Enter(name, IsHidden(tag), _visible);
        if (!_hidden.IsOpen) _main.Enter(name, name == "img" && IsPlace(tag));
        if (!HiddenElements.Contains(name)) return;

        var content = SkipContent(name);
        if (name == "script" && IsInline(tag)) _scriptText += ScriptText.CountIn(content);
    }

    // Data of another type is for search engines, or lies beside a page the server has filled already
    private static bool IsInline(string tag) =>
        AttributeOf(tag, "src") is null && IsRunning(tag);

    private static bool IsRunning(string tag) =>
        AttributeOf(tag, "type") is null or "" or "module" or "text/javascript" or "application/javascript";

    // A picture that comes later has a tiny one in its address meanwhile
    private static bool IsPlace(string tag) =>
        AttributeOf(tag, "src") is not { Length: > 0 } source
        || source.StartsWith("data:", StringComparison.OrdinalIgnoreCase);

    private static string NameOf(string tag)
    {
        var length = tag.AsSpan().IndexOfAny(" \t\r\n\f/>");

        return (length < 0 ? tag : tag[..length]).ToLowerInvariant();
    }

    private void ReadMeta(string tag)
    {
        var directive = AttributeOf(tag, "http-equiv") ?? "";
        if (!directive.Equals("refresh", StringComparison.OrdinalIgnoreCase)) return;

        _refresh ??= AttributeOf(tag, "content");
    }

    private static bool IsAppRoot(string name, string tag) =>
        name == "app-root" || (AttributeOf(tag, "id") is { } id && AppRoots.Contains(id));

    private static string? AttributeOf(string tag, string name) =>
        Attribute()
            .Matches(tag)
            .Where(match => match.Groups["name"].Value.Equals(name, StringComparison.OrdinalIgnoreCase))
            .Select(match => WebUtility.HtmlDecode(match.Groups["value"].Value).Trim())
            .FirstOrDefault();

    private bool IsEmptyFrom(int position)
    {
        while (position < html.Length)
        {
            if (char.IsWhiteSpace(html[position]))
                position++;
            else if (html.AsSpan(position).StartsWith("<!--"))
                position = EndOf("-->", position + 4);
            else
                return html.AsSpan(position).StartsWith("</");
        }

        return true;
    }

    private ReadOnlySpan<char> SkipContent(string name)
    {
        var start = _position;
        var end = html.IndexOf($"</{name}", start, StringComparison.OrdinalIgnoreCase);
        if (end < 0) end = html.Length;

        if (name == "noscript" && AsksForScript(html[start..end])) _asksForScript = true;

        _position = end;
        return html.AsSpan(start, end - start);
    }

    // Its text and not its tags, since a tracking pixel's address may say javascript too
    private static bool AsksForScript(string content) =>
        Tag().Replace(content, " ").Contains("javascript", StringComparison.OrdinalIgnoreCase);

    private int EndOf(string mark, int start)
    {
        var end = start < html.Length
            ? html.IndexOf(mark, start, StringComparison.Ordinal)
            : -1;

        return end < 0
            ? html.Length
            : end + mark.Length;
    }

    // The next `>` outside a quoted attribute value
    private int EndOfTag(int position)
    {
        var quote = '\0';

        for (; position < html.Length; position++)
        {
            var character = html[position];

            if (quote != '\0')
                quote = character == quote ? '\0' : quote;
            else if (character == '>')
                return position + 1;
            else if (character is '"' or '\'' && IsAfterEquals(position))
                quote = character;
        }

        return html.Length;
    }

    // An apostrophe elsewhere in a tag opens no value
    private bool IsAfterEquals(int position)
    {
        do
        {
            position--;
        } while (char.IsWhiteSpace(html[position]));

        return html[position] == '=';
    }

    [GeneratedRegex(@"<main[\s/>]", RegexOptions.IgnoreCase)]
    private static partial Regex MainTag();

    // Stops at the next `<`, or each of a million unclosed ones would read on to the end
    [GeneratedRegex(@"<[^<>]*>")]
    private static partial Regex Tag();

    [GeneratedRegex(@"[\s""/]hidden(?=[\s=/>]|$)", RegexOptions.IgnoreCase)]
    private static partial Regex HiddenAttribute();

    [GeneratedRegex("S:[0-9a-f]+$")]
    private static partial Regex StreamedPart();

    [GeneratedRegex("""=\s*(?:"[^"]*"|'[^']*')""")]
    private static partial Regex QuotedValue();

    [GeneratedRegex(
        """(?<=[\s"'/])(?<name>[a-zA-Z-]+)\s*=\s*"""
        + """(?:"(?<value>[^"]*)"|'(?<value>[^']*)'|(?<value>[^\s"'>]+))""")]
    private static partial Regex Attribute();
}
