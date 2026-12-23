using Microsoft.AspNetCore.Components;
using Crawlstone.Components.Ui.Primitives;

namespace Crawlstone.Components.Ui.Navigation;

/// <summary>
/// One page of a <see cref="Breadcrumbs"/> trail. It only declares the page and renders nothing itself: the trail
/// lays out every item in one list, and <see cref="UiComponentBase.Class"/> and further attributes land on the
/// item's <c>li</c>.
/// </summary>
public class BreadcrumbItem : UiComponentBase
{
    [CascadingParameter]
    private Breadcrumbs? Owner { get; set; }

    /// <summary>The page's address; the trail's last item, the current page, shows no link.</summary>
    [Parameter]
    public string? Href { get; set; }

    /// <summary>The page's name.</summary>
    [Parameter, EditorRequired]
    public RenderFragment? ChildContent { get; set; }

    internal string ItemClassNames => ClassNames("breadcrumbs-item");

    private Breadcrumbs Trail =>
        Owner ?? throw new InvalidOperationException($"A {nameof(BreadcrumbItem)} belongs inside Breadcrumbs.");

    // A name keeps a crumb built in code from an empty item; a misplaced crumb declares after the region, and throws
    protected override void OnParametersSet()
    {
        if (ChildContent is null)
        {
            throw new InvalidOperationException($"A {nameof(BreadcrumbItem)} needs the page's name.");
        }

        Trail.Declare(this);
    }
}
