using Crawlstone.Engine.Infrastructure.Json;

namespace Crawlstone.Engine.Fetch.Actions;

public sealed class PageActionConverter() : TaggedConverter<PageAction>(Types)
{
    private static readonly Dictionary<string, Type> Types =
        new(StringComparer.Ordinal)
        {
            ["wait"] = typeof(WaitAction),
            ["click"] = typeof(ClickAction),
            ["type"] = typeof(TypeAction),
            ["press"] = typeof(PressAction),
            ["scroll"] = typeof(ScrollAction),
            ["screenshot"] = typeof(ScreenshotAction),
            ["scrape"] = typeof(ScrapeAction),
            ["script"] = typeof(ScriptAction),
            ["pdf"] = typeof(PdfAction)
        };

    private static readonly Dictionary<Type, string> Names = Types.ToDictionary(type => type.Value, type => type.Key);

    public static string NameOf(PageAction action) => Names[action.GetType()];
}
