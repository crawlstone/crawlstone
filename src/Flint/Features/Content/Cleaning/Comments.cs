using AngleSharp.Dom;

namespace Flint.Features.Content.Cleaning;

public static class Comments
{
    public static void Remove(IDocument document, CancellationToken cancellationToken)
    {
        var pending = new Stack<INode>();
        pending.Push(document);

        while (pending.TryPop(out var next))
        {
            cancellationToken.ThrowIfCancellationRequested();

            for (var index = next.ChildNodes.Length - 1; index >= 0; index--)
            {
                if (next.ChildNodes[index] is IComment comment)
                    next.RemoveChild(comment);
                else
                    pending.Push(next.ChildNodes[index]);
            }
        }
    }
}
