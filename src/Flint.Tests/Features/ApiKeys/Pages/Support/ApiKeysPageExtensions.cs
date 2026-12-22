using Flint.Components.Ui.Overlays;
using Flint.Features.ApiKeys.Pages;
using Microsoft.AspNetCore.Components;

namespace Flint.Tests.Features.ApiKeys.Pages.Support;

public static class ApiKeysPageExtensions
{
    extension(IRenderedComponent<ApiKeysPage> cut)
    {
        public string Dialog() => cut.Find("dialog").TextContent;

        public string? HeaderButtonReference() =>
            cut.FindAll("button")
                .First(button => button.TextContent.Trim() == "Issue key")
                .GetAttribute("blazor:elementReference");

        public string? FieldReference(int field) =>
            cut.FindAll("dialog input")[field].GetAttribute("blazor:elementReference");

        public string Table() => cut.Find("table").TextContent;

        public async Task ClickAsync(string text)
        {
            var button = cut.FindAll("button").Single(button => button.TextContent.Trim() == text);
            await button.ClickAsync(new());
        }

        // Chooses from a key's menu, which opens the dialog
        public async Task ChooseAsync(string item)
        {
            var menu = cut.FindComponent<DropdownMenu>();
            var entry = menu.Instance.Items.OfType<DropdownMenuItem>().Single(entry => entry.Text == item);

            await cut.InvokeAsync(() => entry.OnSelect.InvokeAsync());
            await cut.WaitForStateAsync(() => cut.FindAll("dialog").Count > 0, Timeouts.Render);
        }

        public async Task TypeAsync(int field, string value)
        {
            var input = cut.FindAll("dialog input")[field];
            await input.InputAsync(new ChangeEventArgs { Value = value });
        }

        public Task SubmitAsync() => cut.Find("dialog form").SubmitAsync();

        // The browser's event after it closed the dialog, which no script of the test raises
        public Task CloseDialogAsync() => cut.Find("dialog").TriggerEventAsync("onclose", EventArgs.Empty);
    }
}
