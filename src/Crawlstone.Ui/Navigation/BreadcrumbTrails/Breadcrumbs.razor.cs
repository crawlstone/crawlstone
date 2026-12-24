using Crawlstone.Ui.Primitives.PartLists;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Ui.Navigation.BreadcrumbTrails;

/// <summary>
/// The trail from a top-level page to the current one. Every item but the last links back; the last is the current
/// page as text, whatever link it was given.
/// </summary>
public partial class Breadcrumbs
{
    /// <summary>
    /// The <see cref="BreadcrumbItem"/>s, from the top-level page to the current one in the order of the markup, an
    /// <c>@if</c> or <c>@foreach</c> around one included. An item inside another component throws, since its place is
    /// unknown.
    /// </summary>
    [Parameter, EditorRequired]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>The landmark's name for screen readers; "Breadcrumb" unless a page holds two trails.</summary>
    [Parameter]
    public string? Label { get; set; }

    private DeclaredParts<BreadcrumbItem> Items => field ??= new(nameof(Breadcrumbs));

    internal void Declare(BreadcrumbItem item) => Items.Declare(item);

    private bool IsCurrent(int index) => index == Items.All.Count - 1;
}
