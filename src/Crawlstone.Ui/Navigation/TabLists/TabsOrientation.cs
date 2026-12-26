namespace Crawlstone.Ui.Navigation.TabLists;

/// <summary>
/// How tabs line up, which also picks the arrow keys that move between them.
/// </summary>
public enum TabsOrientation
{
    /// <summary>
    /// A row of tabs above the panel; ArrowLeft and ArrowRight move.
    /// </summary>
    Horizontal,

    /// <summary>
    /// A column of tabs beside the panel; ArrowUp and ArrowDown move.
    /// </summary>
    Vertical
}
