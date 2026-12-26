using AngleSharp.Dom;
using AngleSharp.Html;

namespace Crawlstone.Engine.Features.Content.Dom;

public static class DomExtensions
{
    extension(INode node)
    {
        /// <summary>
        /// This node and all below it in document order, read as the caller goes on.
        /// </summary>
        public IEnumerable<INode> Nodes(CancellationToken cancellationToken)
        {
            var pending = new Stack<INode>();
            pending.Push(node);

            while (pending.TryPop(out var next))
            {
                cancellationToken.ThrowIfCancellationRequested();
                yield return next;

                for (var index = next.ChildNodes.Length - 1; index >= 0; index--)
                {
                    pending.Push(next.ChildNodes[index]);
                }
            }
        }

        /// <summary>
        /// The elements below this node in document order, listed before the caller changes any.
        /// </summary>
        public PageElements Elements(CancellationToken cancellationToken)
        {
            var found = node
                .Nodes(cancellationToken)
                .OfType<IElement>()
                .Where(element => element != node)
                .ToList();

            return new PageElements(found, cancellationToken);
        }
    }

    extension(IEnumerable<IElement> elements)
    {
        /// <summary>
        /// Those that stand in none of the others; the elements come in document order.
        /// </summary>
        public IReadOnlyList<IElement> Outermost()
        {
            var outermost = new List<IElement>();

            foreach (var element in elements)
            {
                if (outermost.Count == 0 || !outermost[^1].Contains(element)) outermost.Add(element);
            }

            return outermost;
        }

        /// <summary>
        /// Those with one of these tags above them; the elements come in document order.
        /// </summary>
        public IReadOnlySet<IElement> Within(params string[] tags)
        {
            var within = new HashSet<IElement>();

            foreach (var element in elements)
            {
                if (element.ParentElement is { } parent && (within.Contains(parent) || tags.Contains(parent.LocalName)))
                    within.Add(element);
            }

            return within;
        }
    }

    extension(IElement element)
    {
        /// <summary>
        /// Replaces the element with its children.
        /// </summary>
        public void Unwrap()
        {
            if (element.Parent is not { } parent) return;

            while (element.FirstChild is { } child)
            {
                parent.InsertBefore(child, element);
            }

            parent.RemoveChild(element);
        }

        /// <summary>
        /// Replaces the element with a new one of this name that has its children and nothing else.
        /// </summary>
        public IElement Rename(string name)
        {
            var renamed = element.Owner!.CreateElement(name);
            element.MoveChildrenTo(renamed);
            element.Parent?.ReplaceChild(renamed, element);
            return renamed;
        }

        public void MoveChildrenTo(IElement target)
        {
            while (element.FirstChild is { } child)
            {
                target.AppendChild(child);
            }
        }

        public void WriteInnerHtml(TextWriter writer) =>
            element.ChildNodes.ToHtml(writer, HtmlMarkupFormatter.Instance);

        public bool HasClass(string name) => element.ClassList.Contains(name);

        // A class list past this size says nothing about a language or a tab
        public IReadOnlyList<string> WrapperClasses =>
            element.GetAttribute("class") is { Length: <= 1_000 } classes
                ? classes.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
                : [];
    }
}
