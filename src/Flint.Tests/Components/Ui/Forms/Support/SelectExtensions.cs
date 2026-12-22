using AngleSharp.Dom;
using Flint.Components.Ui.Forms;

namespace Flint.Tests.Components.Ui.Forms.Support;

public static class SelectExtensions
{
    extension<TValue>(IRenderedComponent<Select<TValue>> cut)
    {
        // The browser shows the option the select's value names, so that is the option a person sees chosen
        public IElement SelectedOption()
        {
            var value = cut.Find("select").GetAttribute("value");

            return cut
                .FindAll("option")
                .Single(option => option.GetAttribute("value") == value);
        }

        public IReadOnlyList<string> OptionTexts() =>
        [
            .. cut
                .FindAll("option")
                .Select(option => option.TextContent)
        ];

        // A person picks an option by its text; the change carries that option's value
        public Task ChooseAsync(string text)
        {
            var option = cut
                .FindAll("option")
                .Single(option => option.TextContent == text);

            return cut.Find("select").ChangeAsync(option.GetAttribute("value"));
        }
    }
}
