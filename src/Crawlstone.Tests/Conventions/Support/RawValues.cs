using System.Text.RegularExpressions;

namespace Crawlstone.Tests.Conventions.Support;

// A color literal, length or duration in a CSS value; zero, %, numbers, deg, fr, vw and cqi units are proportions
public static partial class RawValues
{
    // The CSS named and system colors; transparent and currentColor are no color choice and stay allowed
    private static readonly HashSet<string> NamedColors =
    [
        .. """
           aliceblue antiquewhite aqua aquamarine azure beige bisque black blanchedalmond blue blueviolet brown
           burlywood cadetblue chartreuse chocolate coral cornflowerblue cornsilk crimson cyan darkblue darkcyan
           darkgoldenrod darkgray darkgreen darkgrey darkkhaki darkmagenta darkolivegreen darkorange darkorchid darkred
           darksalmon darkseagreen darkslateblue darkslategray darkslategrey darkturquoise darkviolet deeppink
           deepskyblue dimgray dimgrey dodgerblue firebrick floralwhite forestgreen fuchsia gainsboro ghostwhite gold
           goldenrod gray green greenyellow grey honeydew hotpink indianred indigo ivory khaki lavender lavenderblush
           lawngreen lemonchiffon lightblue lightcoral lightcyan lightgoldenrodyellow lightgray lightgreen lightgrey
           lightpink lightsalmon lightseagreen lightskyblue lightslategray lightslategrey lightsteelblue lightyellow
           lime limegreen linen magenta maroon mediumaquamarine mediumblue mediumorchid mediumpurple mediumseagreen
           mediumslateblue mediumspringgreen mediumturquoise mediumvioletred midnightblue mintcream mistyrose moccasin
           navajowhite navy oldlace olive olivedrab orange orangered orchid palegoldenrod palegreen paleturquoise
           palevioletred papayawhip peachpuff peru pink plum powderblue purple rebeccapurple red rosybrown royalblue
           saddlebrown salmon sandybrown seagreen seashell sienna silver skyblue slateblue slategray slategrey snow
           springgreen steelblue tan teal thistle tomato turquoise violet wheat white whitesmoke yellow yellowgreen
           accentcolor accentcolortext activetext buttonborder buttonface buttontext canvas canvastext field
           fieldtext graytext highlight highlighttext linktext mark marktext selecteditem selecteditemtext visitedtext
           """.Split((char[])[' ', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries)
    ];

    // Every raw color, length or duration in the value, as written
    public static IEnumerable<string> In(string value) => ColorsIn(value).Concat(MeasuresIn(value));

    public static IEnumerable<string> ColorsIn(string value)
    {
        var code = Readable(value);

        var literals = HexColor()
            .Matches(code)
            .Select(match => match.Value);

        var functions = ColorFunction()
            .Matches(code)
            .Select(match => $"{match.Value}...)");

        var names = Word()
            .Matches(code)
            .Select(match => match.Value)
            .Where(word => NamedColors.Contains(word.ToLowerInvariant()));

        return literals.Concat(functions).Concat(names);
    }

    private static IEnumerable<string> MeasuresIn(string value) =>
        Measure()
            .Matches(Readable(value))
            .Select(match => match.Value);

    // Strings and urls hold names and paths, no values
    private static string Readable(string value) => Text().Replace(Url().Replace(value, ""), "");

    [GeneratedRegex(@"#[0-9a-fA-F]{3,8}\b")]
    private static partial Regex HexColor();

    // light-dark() picks a theme's value, which only the tokens file does
    [GeneratedRegex(@"\b(rgba?|hsla?|hwb|lab|lch|oklab|oklch|color|light-dark)\(", RegexOptions.IgnoreCase)]
    private static partial Regex ColorFunction();

    [GeneratedRegex(@"(?<![\w-])[a-zA-Z]+(?![\w-])")]
    private static partial Regex Word();

    // Units in any case and numbers with an exponent, since CSS reads 10PX and 1e1px as lengths
    [GeneratedRegex(
        @"(?<![\w.#-])-?(\d+\.?\d*|\.\d+)(e[+-]?\d+)?(px|rem|em|ex|ch|cap|ic|rlh|lh|pt|pc|cm|mm|q|in|ms|s)\b",
        RegexOptions.IgnoreCase)]
    private static partial Regex Measure();

    [GeneratedRegex(@"url\([^)]*\)", RegexOptions.IgnoreCase)]
    private static partial Regex Url();

    [GeneratedRegex("\"[^\"]*\"|'[^']*'")]
    private static partial Regex Text();
}
