using AngleSharp.Dom;

namespace Crawlstone.Engine.Features.Content.Dom;

/// <summary>
/// Removes zero-width and direction marks, which never belong to the label of a link.
/// </summary>
public static class TextMarks
{
    private static readonly char[] Marks =
        ['\u200B', '\u200C', '\u200D', '\u200E', '\u200F', '\u202A', '\u202B', '\u202C', '\u202D', '\u202E', '\uFEFF'];

    public static string Without(string text) => string.Concat(text.Where(character => !Marks.Contains(character)));

    public static void Strip(IElement element, CancellationToken cancellationToken)
    {
        var pending = new Stack<INode>();
        pending.Push(element);

        while (pending.TryPop(out var next))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (next is IText text && text.Data.AsSpan().IndexOfAny(Marks) >= 0) text.Data = Without(text.Data);

            foreach (var child in next.ChildNodes)
            {
                pending.Push(child);
            }
        }
    }
}
