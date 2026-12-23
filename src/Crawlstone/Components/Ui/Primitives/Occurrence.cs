namespace Crawlstone.Components.Ui.Primitives;

/// <summary>
/// An item of a list as itself rather than its place: what it equals, how many equal ones stand before it and how many
/// the list holds. A list that changes, shrinks or reorders under a choice then never leaves it pointing at another
/// item: among equal items a changed number of them means the chosen one is gone.
/// </summary>
internal readonly record struct Occurrence<T>(T Item, int Before, int Among)
{
    /// <summary>The item at the index; null for an index the list does not have.</summary>
    public static Occurrence<T>? Of(IReadOnlyList<T> items, int index)
    {
        if (index < 0 || index >= items.Count) return null;

        var item = items[index];
        var earlier = items.Take(index).ToList();
        return new Occurrence<T>(item, CountIn(earlier, item), CountIn(items, item));
    }

    /// <summary>Where the item stands in the list now; -1 when the list no longer has it.</summary>
    public int IndexIn(IReadOnlyList<T> items)
    {
        if (CountIn(items, Item) != Among) return -1;

        var skipped = 0;
        for (var index = 0; index < items.Count; index++)
        {
            if (!EqualityComparer<T>.Default.Equals(items[index], Item)) continue;
            if (skipped++ == Before) return index;
        }

        return -1;
    }

    /// <summary>The list still has items equal to this one, but no longer says which of them it was.</summary>
    public bool IsInDoubtIn(IReadOnlyList<T> items)
    {
        var count = CountIn(items, Item);
        return count > 0 && count != Among;
    }

    private static int CountIn(IReadOnlyList<T> items, T item) =>
        items.Count(other => EqualityComparer<T>.Default.Equals(other, item));
}
