namespace Crawlstone.Components.Ui.Overlays;

// Where an arrow moves the active option of a list that wraps, as an index into its options, -1 for none
internal static class ListStep
{
    // From no option a step forward lands on the first and one back on the last; past an end it wraps to the other
    public static int Next(int from, int step, int count)
    {
        if (count == 0) return -1;
        if (from >= 0) return (from + step + count) % count;

        return step > 0
            ? 0
            : count - 1;
    }
}
