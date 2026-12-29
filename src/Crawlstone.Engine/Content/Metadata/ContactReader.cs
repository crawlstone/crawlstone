using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Crawlstone.Engine.Content.Dom;
using Crawlstone.Engine.Content.Pipeline;

namespace Crawlstone.Engine.Content.Metadata;

/// <summary>
/// Finds email addresses and phone numbers in the links and the text of a page.
/// </summary>
public static partial class ContactReader
{
    private const int MaxContacts = LinkReader.MaxLinks;

    private const string Mail = "mailto:";

    private const string Phone = "tel:";

    // The dialed prefix of international numbers in most countries
    private const string DialedPlus = "00";

    // `logo@2x.png` is a file
    private static readonly HashSet<string> FileEndings =
        new(
            [
                "avif", "bmp", "css", "gif", "htm", "html", "ico", "jpeg", "jpg", "js", "json", "map", "mjs", "pdf",
                "png", "svg", "tif", "tiff", "ttf", "webm", "webp", "woff", "xml"
            ],
            StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyList<string> Emails(INode root, PageBudget budget)
    {
        var linked = TargetsOf(root, Mail, budget).SelectMany(target => target.Split(','));

        return Limited(linked.SelectMany(EmailsIn).Concat(EmailsIn(BlockText.Of(root, budget.Token))), budget);
    }

    public static IReadOnlyList<string> PhoneNumbers(INode root, PageBudget budget)
    {
        var linked = TargetsOf(root, Phone, budget).Select(DialedNumber);

        return Limited(linked.SelectMany(NumbersIn).Concat(NumbersIn(BlockText.Of(root, budget.Token))), budget);
    }

    public static IReadOnlyList<string> Emails(string text, PageBudget budget) => Limited(EmailsIn(text), budget);

    public static IReadOnlyList<string> PhoneNumbers(string text, PageBudget budget) =>
        Limited(NumbersIn(text), budget);

    // What the links with this scheme lead to, without their parameters
    private static IEnumerable<string> TargetsOf(INode root, string scheme, PageBudget budget) =>
        root
            .Elements(budget.Token)
            .Where(element => element.LocalName is "a" or "area")
            .Select(element => element.GetAttribute("href"))
            .OfType<string>()
            .Where(target => target.StartsWith(scheme, StringComparison.OrdinalIgnoreCase))
            .Select(target => Uri.UnescapeDataString(target[scheme.Length..].Split('?', ';')[0]));

    private static string DialedNumber(string target)
    {
        var number = target.Trim();

        return number.StartsWith(DialedPlus, StringComparison.Ordinal)
            ? $"+{number[DialedPlus.Length..]}"
            : number;
    }

    private static IEnumerable<string> EmailsIn(string text) =>
        Email()
            .Matches(text)
            .Select(match => match.Value)
            .Where(address => !address.Contains("..", StringComparison.Ordinal))
            .Where(address => !FileEndings.Contains(address[(address.LastIndexOf('.') + 1)..]));

    private static IEnumerable<string> NumbersIn(string text) =>
        International()
            .Matches(text)
            .Select(match => match.Value.Replace("(0)", "", StringComparison.Ordinal))
            .Select(number => $"+{string.Concat(number.Where(char.IsAsciiDigit))}");

    private static List<string> Limited(IEnumerable<string> contacts, PageBudget budget)
    {
        var limited = new List<string>();

        foreach (var contact in contacts.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            budget.Token.ThrowIfCancellationRequested();

            if (limited.Count == MaxContacts)
            {
                budget.Warn($"Only the first {MaxContacts} contacts are listed.");
                break;
            }

            limited.Add(contact);
        }

        return limited;
    }

    // The look behind lets a long word be tried once, not from each of its characters
    [GeneratedRegex(
        """(?<![\w.%+\-])[\w%+\-](?:[\w.%+\-]{0,62}[\w%+\-])?"""
        + """@(?:[\p{L}\p{N}][\p{L}\p{N}\-]{0,62}\.){1,8}\p{L}{2,24}(?![\w\-])""",
        RegexOptions.CultureInvariant)]
    private static partial Regex Email();

    // With the ten digits North America has behind its 1; elsewhere the length differs, up to 15 in all
    [GeneratedRegex(
        """
        (?<![\w+])\+
        (?: 1 (?: (?: [\ \u00A0./()\-]{0,2} | \ /\  ) [0-9] ){10}
          | [2-9][0-9]{0,2} (?: [\ \u00A0]?\(0\) )? (?: (?: [\ \u00A0./()\-]{0,2} | \ /\  ) [0-9] ){6,12} )
        (?![0-9])
        """,
        RegexOptions.CultureInvariant | RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex International();
}
