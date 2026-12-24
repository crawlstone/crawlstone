using Crawlstone.Ui.Foundations.Icons;
using Crawlstone.Ui.Overlays.Menus;
using Crawlstone.Ui.Overlays.Toasts;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Components.Gallery;

public partial class GalleryOverlays
{
    private static readonly string[] Hosts = ["example.com", "example.org", "docs.example.net", "shop.example.com"];

    private static readonly string[] Reasons = ["Leaked", "No longer used", "Replaced by a new key"];

    private bool _dialogOpen;

    private bool _sheetOpen;

    private string? _host;

    private string? _reason;

    [Inject]
    private ToastService Toasts { get; set; } = null!;

    private static IReadOnlyList<DropdownMenuEntry> Menu =>
    [
        new DropdownMenuLabel("Outreach"),
        new DropdownMenuItem("Rename", IconName.Pencil),
        new DropdownMenuItem("Rotate key", IconName.RefreshCw, "Ctrl+R"),
        new DropdownMenuItem("Change limit", IconName.SlidersHorizontal, Disabled: true),
        new DropdownMenuSeparator(),
        new DropdownMenuItem("Revoke key", IconName.Trash, Destructive: true)
    ];

    private void Notify() => Toasts.Show("Key renamed");
}
