using System.Globalization;
using System.Text.RegularExpressions;

namespace Crawlstone.Engine.Content.Documents;

/// <summary>
/// The place where a page of a PDF begins.
/// On its way through HTML and markdown it is a paragraph no document can hold, since its text loses U+FFFE.
/// </summary>
public static partial class PageMark
{
    public static string Of(int page) => string.Create(CultureInfo.InvariantCulture, $"<p>\uFFFE{page}\uFFFE</p>\n");

    public static string? InMarkdown(string? markdown) =>
        markdown is null
            ? null
            : Mark().Replace(markdown, "---\n\n<!-- page $1 -->");

    public static string? InHtml(string? html) =>
        html is null
            ? null
            : MarkedParagraph().Replace(html, "<!-- page $1 -->");

    [GeneratedRegex("\uFFFE([0-9]+)\uFFFE")]
    private static partial Regex Mark();

    [GeneratedRegex("<p>\uFFFE([0-9]+)\uFFFE</p>")]
    private static partial Regex MarkedParagraph();
}
