using Microsoft.AspNetCore.Components;
using Crawlstone.Components.Ui.Foundations;
using Crawlstone.Components.Ui.Primitives;

namespace Crawlstone.Components.Ui.Navigation;

/// <summary>
/// One tab of <see cref="Tabs"/> and its panel. It only declares them and renders nothing itself: the tabs lay out
/// every tab in one list, and <see cref="UiComponentBase.Class"/> and further attributes land on the tab's button.
/// </summary>
public class TabItem : UiComponentBase
{
    [CascadingParameter]
    private Tabs? Owner { get; set; }

    /// <summary>The key <see cref="Tabs.Value"/> names this tab by.</summary>
    [Parameter, EditorRequired]
    public string Value { get; set; } = "";

    [Parameter, EditorRequired]
    public string Title { get; set; } = "";

    [Parameter]
    public IconName? Icon { get; set; }

    /// <summary>A tab that cannot be selected; arrow keys pass over it.</summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>The panel's content, rendered while the tab is selected.</summary>
    [Parameter, EditorRequired]
    public RenderFragment? ChildContent { get; set; }

    internal string TabId { get; } = ElementIds.Next("tab");

    internal string PanelId { get; } = ElementIds.Next("tab-panel");

    internal string TabClassNames => ClassNames("tabs-trigger");

    internal ElementReference TabElement { get; set; }

    private Tabs Tabs => Owner ?? throw new InvalidOperationException($"A {nameof(TabItem)} belongs inside Tabs.");

    // Content keeps a tab built in code from an empty panel; a misplaced tab declares after the region, and throws
    protected override void OnParametersSet()
    {
        if (ChildContent is null)
        {
            throw new InvalidOperationException($"A {nameof(TabItem)} needs the panel's content.");
        }

        Tabs.Declare(this);
    }
}
