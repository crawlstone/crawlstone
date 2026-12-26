using AngleSharp.Dom;

namespace Crawlstone.Engine.Features.Content.Markdown;

// Without them "10" and a raised "6" would read 106
/// <summary>
/// Writes raised and lowered numbers as the Unicode characters for them.
/// </summary>
public static class RaisedText
{
    private const int Longest = 20;

    private const string Plain = "0123456789+-−=()ni";

    private const string Raised = "⁰¹²³⁴⁵⁶⁷⁸⁹⁺⁻⁻⁼⁽⁾ⁿⁱ";

    private const string Lowered = "₀₁₂₃₄₅₆₇₈₉₊₋₋₌₍₎ₙᵢ";

    /// <summary>
    /// The text as raised or lowered characters, <c>null</c> when it holds more, such as a link or a word.
    /// </summary>
    public static string? Of(IElement element)
    {
        if (element.ChildNodes is not [IText { Data: { Length: > 0 and <= Longest } text }]) return null;

        var signs = element.LocalName == "sup" ? Raised : Lowered;
        var isKnown = text.All(Plain.Contains);

        return isKnown
            ? string.Concat(text.Select(character => signs[Plain.IndexOf(character)]))
            : null;
    }
}
