using AngleSharp.Dom;

namespace Flint.Features.Content.Dom;

public static class DomExtensions
{
    extension(INode node)
    {
        /// <summary>The elements below this node in document order, listed before the caller changes any.</summary>
        public IReadOnlyList<IElement> Elements(CancellationToken cancellationToken)
        {
            var found = new List<IElement>();
            var pending = new Stack<INode>();
            pending.Push(node);

            while (pending.TryPop(out var next))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (next is IElement element && next != node) found.Add(element);

                for (var index = next.ChildNodes.Length - 1; index >= 0; index--)
                {
                    pending.Push(next.ChildNodes[index]);
                }
            }

            return found;
        }
    }

    extension(IElement element)
    {
        /// <summary>Puts the element's children where it stands.</summary>
        public void Unwrap()
        {
            if (element.Parent is not { } parent) return;

            while (element.FirstChild is { } child)
            {
                parent.InsertBefore(child, element);
            }

            parent.RemoveChild(element);
        }

        /// <summary>A new element of this name with the children and nothing else, in the element's place.</summary>
        public IElement Rename(string name)
        {
            var renamed = element.Owner!.CreateElement(name);

            while (element.FirstChild is { } child)
            {
                renamed.AppendChild(child);
            }

            element.Parent?.ReplaceChild(renamed, element);
            return renamed;
        }

        public bool HasClass(string name) => element.ClassList.Contains(name);

        // Read once per child, so a wrapper's megabyte of classes would be read a hundred thousand times
        public IReadOnlyList<string> WrapperClasses =>
            element.GetAttribute("class") is { Length: <= 1_000 } classes
                ? classes.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
                : [];
    }
}
