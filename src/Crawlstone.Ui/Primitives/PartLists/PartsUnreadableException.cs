namespace Crawlstone.Ui.Primitives.PartLists;

/// <summary>
/// Thrown when a parent of parts, such as Tabs or a DataTable, cannot find a declared part in what Blazor rendered.
/// No page causes it: Blazor changed how it fills its render tree, and <c>DeclaredParts</c> needs a fix.
/// </summary>
public sealed class PartsUnreadableException(string parent, Type part) : InvalidOperationException(
    $"{parent} could not find a {part.Name} that declared itself among the frames of its region, so it cannot tell "
    + "the order of its parts. Blazor's render tree no longer holds what DeclaredParts reads.");
