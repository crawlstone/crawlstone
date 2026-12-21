using Flint.Components.Shell.Navigation;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace Flint.Components.Shell;

public sealed partial class PlaceholderPage : IDisposable
{
    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    // Null once a navigation leaves the placeholder's own routes, right before the router replaces the page
    private NavEntry? Entry => NavEntries.All.SingleOrDefault(entry => entry.IsActiveAt(CurrentPath));

    private string CurrentPath => new Uri(Navigation.Uri).AbsolutePath;

    // From one of its routes to the next Blazor keeps the instance, and without parameters renders nothing anew
    protected override void OnInitialized() => Navigation.LocationChanged += RenderEntry;

    public void Dispose() => Navigation.LocationChanged -= RenderEntry;

    private void RenderEntry(object? sender, LocationChangedEventArgs args) => _ = InvokeAsync(StateHasChanged);
}
