using System.Net;
using Crawlstone.Engine.Content.Encodings;
using Crawlstone.Engine.Content.Markdown;

namespace Crawlstone.Engine.Content.Pipeline;

/// <summary>
/// Makes the parts of a body that is not HTML: JSON and XML fenced, text and Markdown as they are.
/// </summary>
public static class TextContent
{
    public static string MarkdownOf(DocumentKind kind, string text) =>
        kind switch
        {
            DocumentKind.Json => Fenced("json", text),

            DocumentKind.Xml => Fenced("xml", text),

            _ => text.ReplaceLineEndings("\n").TrimEnd() + "\n"
        };

    public static void WriteHtml(string text, TextWriter writer)
    {
        writer.Write("<pre>");
        WebUtility.HtmlEncode(text, writer);
        writer.Write("</pre>");
    }

    // The fence is longer than any run of backticks inside
    private static string Fenced(string language, string text)
    {
        var fence = new string('`', Math.Max(3, LongestRun(text) + 1));

        return $"{fence}{language}\n{text.ReplaceLineEndings("\n").TrimEnd()}\n{fence}\n";
    }

    private static int LongestRun(string text)
    {
        var (longest, run) = (0, 0);

        foreach (var character in text)
        {
            run = character == '`' ? run + 1 : 0;
            longest = Math.Max(longest, run);
        }

        return longest;
    }
}
