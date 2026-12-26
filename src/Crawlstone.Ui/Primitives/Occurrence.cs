namespace Crawlstone.Ui.Primitives;

// An item by equality and position among equals, so a changed list never leaves a choice on another item
internal readonly record struct Occurrence<T>(T Item, int Before, int Among)
{
    // The item at the index; null for an index the list does not have
    public static Occurrence<T>? Of(IReadOnlyList<T> items, int index)
    {
        if (index < 0 || index >= items.Count) return null;

        var item = items[index];
        var earlier = items.Take(index).ToList();
        return new Occurrence<T>(item, CountIn(earlier, item), CountIn(items, item));
    }

    // Where the item stands in the list now; -1 when the list no longer has it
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

    // The list still has items equal to this one, but no longer says which of them it was
    public bool IsInDoubtIn(IReadOnlyList<T> items)
    {
        var count = CountIn(items, Item);
        return count > 0 && count != Among;
    }

    private static int CountIn(IReadOnlyList<T> items, T item) =>
        items.Count(other => EqualityComparer<T>.Default.Equals(other, item));
}
