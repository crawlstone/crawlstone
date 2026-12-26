using AngleSharp.Dom;
using Crawlstone.Engine.Features.Content.Dom;

namespace Crawlstone.Engine.Features.Content.MainContent;

/// <summary>
/// The sentences below each element, which sets content apart from links and labels.
/// </summary>
public sealed class Prose
{
    // A dozen words in one block, or fewer in a script that writes a word with one or two signs
    private const int Sentence = 60;

    private const int DenseSentence = 20;

    private static readonly HashSet<string> NoSentence = ["a", "h1", "h2", "h3", "h4", "h5", "h6"];

    private static readonly HashSet<string> Inline =
    [
        "span", "b", "strong", "i", "em", "small", "code", "abbr", "u", "sup", "sub", "br", "font", "label", "time",
        "q", "cite", "s", "del", "ins", "kbd", "mark"
    ];

    private readonly Dictionary<IElement, int> _below = [];

    /// <summary>
    /// The elements are all below the root, in document order; a frame's text is none.
    /// </summary>
    public Prose(IElement root, PageElements elements, Func<IElement, bool> isFrame)
    {
        var own = new Dictionary<IElement, (int Length, bool IsDense)>();
        var outside = new HashSet<IElement>();

        // Parents come first, so each knows whether it stands in a link, a heading or a frame
        foreach (var element in elements.Prepend(root))
        {
            var isOutside = element != root
                && (NoSentence.Contains(element.LocalName)
                    || outside.Contains(element.ParentElement!)
                    || isFrame(element));
            if (isOutside)
                outside.Add(element);
            else
                AddTexts(element, own);
        }

        // Children come first, so each block has its inline text before it is measured
        for (var index = elements.Count - 1; index >= 0; index--)
        {
            Rise(elements[index], own);
        }

        Measure(root, own);
    }

    public int this[IElement element] => _below.GetValueOrDefault(element);

    private static void AddTexts(IElement element, Dictionary<IElement, (int Length, bool IsDense)> own)
    {
        foreach (var text in element.ChildNodes.OfType<IText>())
        {
            Add(own, element, (TextSizes.Visible(text.Data), text.Data.Any(IsDense)));
        }
    }

    // Kana, Chinese signs and Korean syllables
    private static bool IsDense(char character) =>
        character is (>= '\u3040' and <= '\u9FFF') or (>= '\uAC00' and <= '\uD7A3');

    private void Rise(IElement element, Dictionary<IElement, (int Length, bool IsDense)> own)
    {
        if (element.ParentElement is not { } parent) return;

        if (Inline.Contains(element.LocalName))
        {
            if (own.TryGetValue(element, out var text)) Add(own, parent, text);
        }
        else
        {
            Measure(element, own);
        }

        if (_below.TryGetValue(element, out var below)) _below[parent] = this[parent] + below;
    }

    private void Measure(IElement block, Dictionary<IElement, (int Length, bool IsDense)> own)
    {
        var (length, isDense) = own.GetValueOrDefault(block);
        if (length >= (isDense ? DenseSentence : Sentence)) _below[block] = this[block] + length;
    }

    private static void Add(
        Dictionary<IElement, (int Length, bool IsDense)> own, IElement element, (int Length, bool IsDense) text)
    {
        var (length, isDense) = own.GetValueOrDefault(element);
        own[element] = (length + text.Length, isDense || text.IsDense);
    }
}
