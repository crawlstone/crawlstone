using System.Globalization;
using Crawlstone.Engine.Features;

namespace Crawlstone.Playground.Drafts;

/// <summary>
/// What is wrong with a draft, by the field of the API it goes into.
/// </summary>
public sealed class DraftProblems
{
    private readonly Dictionary<string, string> _byField = [];

    public IReadOnlyDictionary<string, string> ByField => _byField;

    // The first problem of a field stands for it
    public void Add(string field, string problem) => _byField.TryAdd(field, problem);

    /// <summary>
    /// A whole number, or null for an empty field.
    /// </summary>
    public int? Number(string field, string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        if (int.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var number)) return number;

        Add(field, "Enter a whole number.");
        return null;
    }

    /// <summary>
    /// The text of a field that can't stay empty.
    /// </summary>
    public string Text(string field, string text, string problem)
    {
        if (string.IsNullOrWhiteSpace(text)) Add(field, problem);

        return text;
    }

    public static string Written(int number) => number.ToString(CultureInfo.InvariantCulture);
}
