using AngleSharp.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.Cleaning;

// The many ways a page names the language of a code block
public static class CodeLanguage
{
    private const int Wrappers = 3;

    private static readonly string[] Prefixes = ["language-", "lang-", "highlight-source-", "highlight-"];

    private static readonly string[] NoLanguage = ["default", "none", "source", "text", "plaintext"];

    public static string? Of(IElement block)
    {
        var code = block.Children.FirstOrDefault(child => child.LocalName == "code");

        return Ancestry(code ?? block)
            .Take(Wrappers + 2)
            .Select(NamedOn)
            .FirstOrDefault(language => language is not null);
    }

    private static IEnumerable<IElement> Ancestry(IElement element)
    {
        for (var next = element; next is not null; next = next.ParentElement)
        {
            yield return next;
        }
    }

    private static string? NamedOn(IElement element) =>
        Valid(element.GetAttribute("data-lang"))
        ?? Valid(element.GetAttribute("data-language"))
        ?? element.WrapperClasses.Select(FromClass).FirstOrDefault(language => language is not null)
        ?? FromBrush(string.Join(' ', element.WrapperClasses));

    private static string? FromClass(string name) =>
        Prefixes
            .Where(prefix => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            .Select(prefix => Valid(name[prefix.Length..]))
            .FirstOrDefault();

    // `class="brush: js"`
    private static string? FromBrush(string? classes)
    {
        var start = classes?.IndexOf("brush:", StringComparison.OrdinalIgnoreCase) ?? -1;

        return start < 0
            ? null
            : Valid(classes![(start + "brush:".Length)..].Trim().Split(' ', ';')[0]);
    }

    // Only a name can follow a fence
    private static string? Valid(string? language)
    {
        var name = language?.Trim().ToLowerInvariant();

        return name is { Length: > 0 and <= 30 }
            && name.All(character => char.IsAsciiLetterOrDigit(character) || "+#-_.".Contains(character))
            && !NoLanguage.Contains(name)
                ? name
                : null;
    }
}
