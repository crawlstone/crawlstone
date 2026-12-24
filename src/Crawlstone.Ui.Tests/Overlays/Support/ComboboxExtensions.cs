using AngleSharp.Dom;
using Crawlstone.Ui.Overlays.Comboboxes;

namespace Crawlstone.Ui.Tests.Overlays.Support;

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
