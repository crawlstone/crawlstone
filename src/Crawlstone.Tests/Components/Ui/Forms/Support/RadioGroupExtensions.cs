using AngleSharp.Dom;
using Microsoft.AspNetCore.Components;
using Crawlstone.Components.Ui.Forms;

namespace Crawlstone.Tests.Components.Ui.Forms.Support;

public static class RadioGroupExtensions
{
    extension<TValue>(IRenderedComponent<RadioGroup<TValue>> cut)
    {
        // A radio is found by its label, as a person finds it
        public IElement Radio(string label)
        {
            var id = cut
                .FindAll("label")
                .Single(element => element.TextContent == label)
                .GetAttribute("for");

            return cut.Find($"input#{id}");
        }

        public IReadOnlyList<string?> DistinctRadioNames() =>
        [
            .. cut
                .FindAll("input[type=radio]")
                .Select(radio => radio.GetAttribute("name"))
                .Distinct()
        ];

        public IReadOnlyList<string> CheckedLabels() =>
        [
            .. cut
                .FindAll("input[type=radio]")
                .Where(radio => radio.HasAttribute("checked"))
                .Select(radio => cut.Find($"label[for='{radio.Id}']").TextContent)
        ];

        // The browser checks the radio, then raises change on it
        public Task ChooseAsync(string label) => cut.Radio(label).ChangeAsync(new ChangeEventArgs());
    }
}
