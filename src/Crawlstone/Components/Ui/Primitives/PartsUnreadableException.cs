namespace Crawlstone.Components.Ui.Primitives;

/// <summary>
/// Thrown when a parent of parts (Tabs, Breadcrumbs, a DataTable's columns) cannot find a part that declared itself
/// among the frames Blazor rendered for its region: the way Blazor fills its render tree changed, and the parent
/// would show its parts in the wrong order or not at all. Nothing a page does causes it; it needs a fix in
/// <c>DeclaredParts</c>.
/// </summary>
public sealed class PartsUnreadableException(string parent, Type part) : InvalidOperationException(
    $"{parent} could not find a {part.Name} that declared itself among the frames of its region, so it cannot tell "
    + "the order of its parts. Blazor's render tree no longer holds what DeclaredParts reads.");
