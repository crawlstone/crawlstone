using AngleSharp.Dom;
using Flint.Components.Ui.Overlays;

namespace Flint.Tests.Components.Ui.Overlays.Support;

public static class ComboboxExtensions
{
    extension(IRenderedComponent<Combobox<City>> cut)
    {
        // The texts of the options the list shows, in order
        public IReadOnlyList<string> OptionTexts() =>
            [
                .. cut.FindAll("[role=option]")
                    .Select(option => option.TextContent.Trim())
            ];

        public IElement Option(City city) =>
            cut.FindAll("[role=option]").Single(option => option.TextContent.Trim() == city.Name);

        public string? ActiveId => cut.Find("input").GetAttribute("aria-activedescendant");
    }
}
