using AngleSharp.Dom;
using Crawlstone.Components.Ui.Forms;
using Microsoft.AspNetCore.Components.Web;

namespace Crawlstone.Tests.Components.Ui.Forms.Support;

public static class SelectExtensions
{
    extension<TValue>(IRenderedComponent<Select<TValue>> cut)
    {
        public IElement Trigger() => cut.Find("button[role=combobox]");

        public bool IsOpen => cut.Trigger().GetAttribute("aria-expanded") == "true";

        public IReadOnlyList<string> OptionTexts() =>
        [
            .. cut
                .FindAll("[role=option] .select-option-text")
                .Select(option => option.TextContent)
        ];

        // The option the keys and the pointer are on, which the trigger points at
        public string? ActiveOption()
        {
            var id = cut.Trigger().GetAttribute("aria-activedescendant");

            return id is null
                ? null
                : cut.Find($"#{id} .select-option-text").TextContent;
        }

        public IReadOnlyList<string> SelectedOptions() =>
        [
            .. cut
                .FindAll("[role=option][aria-selected=true] .select-option-text")
                .Select(option => option.TextContent)
        ];

        public Task PressAsync(string key, bool alt = false) =>
            cut.Trigger().KeyDownAsync(new KeyboardEventArgs { Key = key, AltKey = alt });

        // A person opens the list and clicks an option by its text
        public async Task ChooseAsync(string text)
        {
            await cut.Trigger().ClickAsync(new MouseEventArgs());

            var option = cut
                .FindAll("[role=option]")
                .Single(option => option.QuerySelector(".select-option-text")!.TextContent == text);

            await option.ClickAsync(new MouseEventArgs());
        }
    }
}
