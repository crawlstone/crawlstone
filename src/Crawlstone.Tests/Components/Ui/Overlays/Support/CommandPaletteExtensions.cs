using Crawlstone.Components.Ui.Overlays;

namespace Crawlstone.Tests.Components.Ui.Overlays.Support;

public static class CommandPaletteExtensions
{
    extension(IRenderedComponent<CommandPalette> cut)
    {
        // The texts of the commands the palette shows, in order
        public IReadOnlyList<string> CommandTexts() =>
            [
                .. cut.FindAll("[role=option]")
                    .Select(option => option.TextContent.Trim())
            ];

        public string? ActiveId => cut.Find("input").GetAttribute("aria-activedescendant");

        public string OptionId(int index) => cut.FindAll("[role=option]")[index].Id!;

        public string ActiveText() => cut.Find($"#{cut.ActiveId}").TextContent.Trim();

        // From the active command, ArrowDown once per command: the commands the field pointed at, in that order
        public async Task<IReadOnlyList<string>> WalkAsync()
        {
            var walked = new List<string>();
            var count = cut.FindAll("[role=option]").Count;
            for (var step = 0; step < count; step++)
            {
                walked.Add(cut.ActiveText());
                await cut.Find("input").KeyDownAsync(Key.Down);
            }

            return walked;
        }
    }
}
