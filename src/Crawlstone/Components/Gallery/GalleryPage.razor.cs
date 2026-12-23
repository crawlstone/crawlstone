using Microsoft.AspNetCore.Components;

namespace Crawlstone.Components.Gallery;

public partial class GalleryPage
{
    [Inject]
    private IHostEnvironment Environment { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    private bool IsDevelopment => Environment.IsDevelopment();

    protected override void OnInitialized()
    {
        if (!IsDevelopment) Navigation.NotFound();
    }
}
