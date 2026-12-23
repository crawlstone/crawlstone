namespace Crawlstone.Components.Ui.Primitives;

/// <summary>
/// Ids that wire ARIA references (a label to its control, a trigger to its popup), never shown as text.
/// </summary>
public static class ElementIds
{
    private static int _next;

    // An id only has to be unique within one document, so a counter does and nothing random or internal leaks
    public static string Next(string prefix) => $"{prefix}-{Interlocked.Increment(ref _next)}";
}
