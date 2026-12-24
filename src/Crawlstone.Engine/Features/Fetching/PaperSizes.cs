namespace Crawlstone.Engine.Features.Fetching;

/// <summary>The papers a PDF can have, by name and in inches, as Chrome wants them.</summary>
internal static class PaperSizes
{
    public const string Default = "Letter";

    private static readonly Dictionary<string, (double Width, double Height)> Sizes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["A0"] = (33.1, 46.8),
            ["A1"] = (23.4, 33.1),
            ["A2"] = (16.54, 23.4),
            ["A3"] = (11.7, 16.54),
            ["A4"] = (8.27, 11.7),
            ["A5"] = (5.83, 8.27),
            ["A6"] = (4.13, 5.83),
            ["Letter"] = (8.5, 11),
            ["Legal"] = (8.5, 14),
            ["Tabloid"] = (11, 17),
            ["Ledger"] = (17, 11)
        };

    public static bool Has(string name) => Sizes.ContainsKey(name);

    public static (double Width, double Height) Of(string name) => Sizes[name];
}
