using Microsoft.AspNetCore.Components.Web;
using Crawlstone.Components.Ui.Overlays;

namespace Crawlstone.Tests.Components.Ui.Overlays.Support;

public static class DropdownMenuExtensions
{
    extension(IRenderedComponent<DropdownMenu> cut)
    {
        // The item with the tab stop, which has focus while the menu does
        public string ActiveItemText() => cut.Find("[role=menuitem][tabindex='0']").TextContent.Trim();

        // A key typed on the trigger, which keeps focus while an arrow opens the menu
        public Task TypeOnTriggerAsync(string key) => cut.Find("button").KeyDownAsync(new KeyboardEventArgs { Key = key });

        // Lets the held showPopover call return, then waits behind the steps it set off on the renderer
        public async Task ReturnShowAsync(JSRuntimeInvocationHandler showing)
        {
            await cut.InvokeAsync(showing.SetVoidResult);
            await cut.InvokeAsync(() => { });
        }

        // Home, then ArrowDown once per further item: the items focus moved to, in that order
        public async Task<IReadOnlyList<string>> WalkAsync()
        {
            await cut.Find("[role=menu]").KeyDownAsync(Key.Home);

            var walked = new List<string> { cut.ActiveItemText() };
            var count = cut.FindAll("[role=menuitem]").Count;
            for (var step = 1; step < count; step++)
            {
                await cut.Find("[role=menu]").KeyDownAsync(Key.Down);
                walked.Add(cut.ActiveItemText());
            }

            return walked;
        }
    }
}
