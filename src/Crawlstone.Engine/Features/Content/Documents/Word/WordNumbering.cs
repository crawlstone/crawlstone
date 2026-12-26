using System.Globalization;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml.Wordprocessing;

namespace Crawlstone.Engine.Features.Content.Documents.Word;

/// <summary>
/// Counts the items of numbered lists, whose numbers Word does not store.
/// </summary>
public sealed partial class WordNumbering
{
    private const int Levels = 9;

    private readonly Dictionary<int, NumberingInstance> _lists;

    private readonly Dictionary<int, AbstractNum> _kinds;

    // Lists of one kind go on with each other's numbers, unless one says where it starts
    private readonly Dictionary<int, int?[]> _counters = [];

    private readonly HashSet<int> _started = [];

    public WordNumbering(Numbering? numbering)
    {
        _lists = (numbering?.Elements<NumberingInstance>() ?? [])
            .Where(list => list.NumberID?.Value is not null)
            .DistinctBy(list => list.NumberID!.Value)
            .ToDictionary(list => list.NumberID!.Value);
        _kinds = (numbering?.Elements<AbstractNum>() ?? [])
            .Where(kind => kind.AbstractNumberId?.Value is not null)
            .DistinctBy(kind => kind.AbstractNumberId!.Value)
            .ToDictionary(kind => kind.AbstractNumberId!.Value);
    }

    /// <summary>
    /// The label of the next item of a list, or null when the paragraph is no item.
    /// </summary>
    public WordLabel? Next(NumberingProperties? properties)
    {
        // The list 0 takes away the one of the style
        if (properties?.NumberingId?.Val?.Value is not { } id || !_lists.TryGetValue(id, out var list)) return null;
        if (list.AbstractNumId?.Val?.Value is not { } kindId || !_kinds.TryGetValue(kindId, out var kind)) return null;

        var level = Math.Clamp(properties.NumberingLevelReference?.Val?.Value ?? 0, 0, Levels - 1);
        var counters = CountersOf(kindId);
        if (_started.Add(id)) StartAnew(list, counters);

        counters[level] = counters[level] + 1 ?? StartOf(LevelOf(list, kind, level));
        Array.Fill(counters, null, level + 1, Levels - level - 1);

        return LabelOf(level, at => LevelOf(list, kind, at), counters);
    }

    private int?[] CountersOf(int kind)
    {
        if (_counters.TryGetValue(kind, out var counters)) return counters;

        return _counters[kind] = new int?[Levels];
    }

    private static void StartAnew(NumberingInstance list, int?[] counters)
    {
        foreach (var start in list.Elements<LevelOverride>())
        {
            var level = start.LevelIndex?.Value;
            if (level is >= 0 and < Levels && start.StartOverrideNumberingValue?.Val?.Value is { } number)
                counters[level.Value] = number - 1;
        }
    }

    private static Level? LevelOf(NumberingInstance list, AbstractNum kind, int level) =>
        list
            .Elements<LevelOverride>()
            .FirstOrDefault(changed => changed.LevelIndex?.Value == level)
            ?.Level
        ?? kind
            .Elements<Level>()
            .FirstOrDefault(found => found.LevelIndex?.Value == level);

    private static int StartOf(Level? level) => level?.StartNumberingValue?.Val?.Value ?? 1;

    private static WordLabel LabelOf(int level, Func<int, Level?> levels, int?[] counters)
    {
        var own = levels(level);
        var format = own?.NumberingFormat?.Val?.Value ?? NumberFormatValues.Decimal;
        var text = own?.LevelText?.Val?.Value ?? "";

        if (format == NumberFormatValues.Bullet || format == NumberFormatValues.None || text.Length == 0)
            return new WordLabel(level, null, null);
        if (format == NumberFormatValues.Decimal && Plain().IsMatch(text))
            return new WordLabel(level, counters[level], null);

        var label = Places().Replace(text, place =>
        {
            var at = place.ValueSpan[1] - '1';
            return Written(counters[at] ?? StartOf(levels(at)), levels(at)?.NumberingFormat?.Val?.Value);
        });

        return new WordLabel(level, null, label.Trim());
    }

    private static string Written(int number, NumberFormatValues? format)
    {
        if (format == NumberFormatValues.LowerLetter) return Letters(number).ToLowerInvariant();
        if (format == NumberFormatValues.UpperLetter) return Letters(number);
        if (format == NumberFormatValues.LowerRoman) return Roman(number).ToLowerInvariant();

        return format == NumberFormatValues.UpperRoman
            ? Roman(number)
            : number.ToString(CultureInfo.InvariantCulture);
    }

    // After Z comes AA, then BB
    private static string Letters(int number) =>
        number is < 1 or > 260
            ? number.ToString(CultureInfo.InvariantCulture)
            : new string((char)('A' + (number - 1) % 26), (number - 1) / 26 + 1);

    private static string Roman(int number)
    {
        if (number is < 1 or > 3_999) return number.ToString(CultureInfo.InvariantCulture);

        ReadOnlySpan<int> values = [1000, 900, 500, 400, 100, 90, 50, 40, 10, 9, 5, 4, 1];
        string[] digits = ["M", "CM", "D", "CD", "C", "XC", "L", "XL", "X", "IX", "V", "IV", "I"];
        var roman = "";

        for (var index = 0; index < values.Length; index++)
        {
            for (; number >= values[index]; number -= values[index])
            {
                roman += digits[index];
            }
        }

        return roman;
    }

    [GeneratedRegex("^%[1-9][.)]?$")]
    private static partial Regex Plain();

    [GeneratedRegex("%[1-9]")]
    private static partial Regex Places();
}
