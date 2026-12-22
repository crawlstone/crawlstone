namespace Flint.Components.Ui.Primitives;

/// <summary>
/// An item of a list as itself rather than its place: what it equals and how many equal ones stand before it. A list
/// that changes, shrinks or reorders under a choice then never leaves it pointing at another item.
/// </summary>
internal readonly record struct Occurrence<T>(T Item, int Before)
{
    /// <summary>The item at the index; null for an index the list does not have.</summary>
    public static Occurrence<T>? Of(IReadOnlyList<T> items, int index)
    {
        if (index < 0 || index >= items.Count) return null;

        var item = items[index];
        var before = items
            .Take(index)
            .Count(other => EqualityComparer<T>.Default.Equals(other, item));

        return new Occurrence<T>(item, before);
    }

    /// <summary>Where the item stands in the list now; -1 when the list no longer has it.</summary>
    public int IndexIn(IReadOnlyList<T> items)
    {
        var skipped = 0;
        for (var index = 0; index < items.Count; index++)
        {
            if (!EqualityComparer<T>.Default.Equals(items[index], Item)) continue;
            if (skipped++ == Before) return index;
        }

        return -1;
    }
}
