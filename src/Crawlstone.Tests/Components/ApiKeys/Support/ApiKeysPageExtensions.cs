using AngleSharp.Dom;
using Crawlstone.Components.ApiKeys;
using Crawlstone.Ui.Forms.Fields;
using Crawlstone.Ui.Forms.TextInputs;
using Crawlstone.Ui.Foundations.Buttons;
using Crawlstone.Ui.Overlays.Dialogs;
using Crawlstone.Ui.Overlays.Menus;
using Microsoft.AspNetCore.Components;

namespace Crawlstone.Tests.Components.ApiKeys.Support;

public static class ApiKeysPageExtensions
{
    extension(IRenderedComponent<ApiKeysPage> cut)
    {
        public string Dialog() => cut.Find("dialog").TextContent;

        public string HeaderButtonReference() => cut.ButtonReference("Issue key");

        public string ButtonReference(string text) =>
            cut.FindComponents<Button>()
                .First(button => button.Find("button").TextContent.Trim() == text)
                .ReferenceId;

        // By their labels, the first of which takes the focus
        public IEnumerable<string> InvalidFields() =>
            cut.FindAll("dialog .form-field:has([aria-invalid=true]) .form-field-label")
                .Select(label => label.TextContent.Trim().TrimEnd('*').Trim());

        public string Table() => cut.Find("table").TextContent;

        public string Secret() => cut.Find(".key-secret-value").TextContent.Trim();

        public IElement ButtonOf(string text) =>
            cut.FindAll("button").Single(button => button.TextContent.Trim() == text);

        // On the page's own thread, or a list that arrives between the search and the click takes the handler away
        public Task ClickAsync(string text) => cut.InvokeAsync(() => cut.ButtonOf(text).ClickAsync(new()));

        // A click on a button the browser still shows over a slow line, whether it is on the page by then or not
        public Func<Task> LateClick(string text)
        {
            var click = cut.FindComponents<Button>()
                .Single(button => button.Find("button").TextContent.Trim() == text)
                .Instance.OnClick;

            return () => click.InvokeAsync();
        }

        // The same for the open dialog's form
        public Func<Task> LateSubmit()
        {
            var submit = cut.FindComponent<Form>().Instance.OnSubmit;
            return () => submit.InvokeAsync();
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

        public Task SubmitAsync() => cut.InvokeAsync(() => cut.Find("dialog form").SubmitAsync());

        // A form is submitted, and the button of the dialog without one is clicked
        public Task ConfirmAsync(string action) =>
            cut.FindAll("dialog form").Count > 0
                ? cut.SubmitAsync()
                : cut.InvokeAsync(() => cut
                    .FindAll("dialog button")
                    .Single(button => button.TextContent.Trim() == action)
                    .ClickAsync(new()));

        // The browser's event after it closed the dialog, which no script of the test raises
        public Task CloseDialogAsync() =>
            cut.InvokeAsync(() => cut.Find("dialog").TriggerEventAsync("onclose", EventArgs.Empty));
    }
}
