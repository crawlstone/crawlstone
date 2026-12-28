using System.Net;
using System.Text;
using Crawlstone.Engine.Content.Pipeline;
using Crawlstone.Engine.Infrastructure.Errors;

namespace Crawlstone.Engine.Content.Documents;

/// <summary>
/// Builds the HTML of a document; all text is encoded, so none of it is markup.
/// </summary>
public sealed class DocumentHtml
{
    private readonly StringBuilder _html = new();

    public int Length => _html.Length;

    public DocumentHtml Raw(string markup)
    {
        if (_html.Length + markup.Length > PageBudget.MaxWritten) throw TooLong();

        _html.Append(markup);
        return this;
    }

    public DocumentHtml Text(string text) => Raw(Encoded(text));

    public DocumentHtml Element(string name, string text) => Raw($"<{name}>").Text(text).Raw($"</{name}>\n");

    public DocumentHtml Link(string address, string text) => LinkStart(address).Text(text).Raw("</a>");

    public DocumentHtml LinkStart(string address) => Raw($"<a href=\"{Encoded(address)}\">");

    public override string ToString() => _html.ToString();

    // A font without a table of its characters yields control characters, which no HTML may hold
    private static string Encoded(string text)
    {
        var readable = text.Any(IsUnreadable)
            ? string.Concat(text.Where(character => !IsUnreadable(character)))
            : text;

        return WebUtility.HtmlEncode(readable);
    }

    private static bool IsUnreadable(char character) =>
        character is '\ufffe' or '\uffff' || (char.IsControl(character) && character is not ('\n' or '\t'));

    private static CrawlstoneException TooLong() =>
        new(new CrawlstoneError(ErrorCode.TooLarge, "The document holds more text than Crawlstone can write."));
}
