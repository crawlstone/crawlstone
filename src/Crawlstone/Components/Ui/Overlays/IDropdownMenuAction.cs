using Microsoft.AspNetCore.Components;

namespace Crawlstone.Components.Ui.Overlays;

// What the menu's keys and pointer act on, an item or a radio item alike; labels and separators are none
internal interface IDropdownMenuAction
{
    string Text { get; }

    bool Disabled { get; }

    EventCallback OnSelect { get; }
}
