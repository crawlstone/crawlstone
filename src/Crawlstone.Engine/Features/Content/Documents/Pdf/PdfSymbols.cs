using System.Collections.Frozen;
using UglyToad.PdfPig.Content;

namespace Crawlstone.Engine.Features.Content.Documents.Pdf;

/// <summary>
/// Turns characters of picture fonts, such as Symbol and Wingdings, into Unicode.
/// </summary>
public static class PdfSymbols
{
    // Where a font has its own characters; the last two digits are the place
    private const char FirstOwn = '\uf000';

    private const char LastOwn = '\uf0ff';

    // From 0x20 and from 0xa0 on
    private const string SymbolLow =
        " !∀#∃%&∋()∗+,−./0123456789:;<=>?≅ΑΒΧΔΕΦΓΗΙϑΚΛΜΝΟΠΘΡΣΤΥςΩΞΨΖ[∴]⊥_‾αβχδεφγηιϕκλμνοπθρστυϖωξψζ{|}∼";

    private const string SymbolHigh =
        "€ϒ′≤⁄∞ƒ♣♦♥♠↔←↑→↓°±″≥×∝∂•÷≠≡≈…⏐⎯↵ℵℑℜ℘⊗⊕∅∩∪⊃⊇⊄⊂⊆∈∉∠∇®©™∏√⋅¬∧∨⇔⇐⇑⇒⇓◊〈®©™∑⎛⎜⎝⎡⎢⎣⎧⎨⎩⎪\uf0f0〉∫⌠⎮⌡⎞⎟⎠⎤⎥⎦⎫⎬⎭";

    private const string ZapfLow =
        "✁✂✃✄☎✆✇✈✉☛☞✌✍✎✏✐✑✒✓✔✕✖✗✘✙✚✛✜✝✞✟✠✡✢✣✤✥✦✧★✩✪✫✬✭✮✯✰✱✲✳✴✵✶✷✸✹✺✻✼✽✾✿❀❁❂❃❄❅❆❇❈❉❊❋●❍■❏❐❑❒▲▼◆❖◗❘❙❚❛❜❝❞";

    private const string ZapfHigh =
        "❡❢❣❤❥❦❧♣♦♥♠①②③④⑤⑥⑦⑧⑨⑩❶❷❸❹❺❻❼❽❾❿"
        + "➀➁➂➃➄➅➆➇➈➉➊➋➌➍➎➏➐➑➒➓➔→↔↕➘➙➚➛➜➝➞➟➠➡➢➣➤➥➦➧➨➩➪➫➬➭➮➯\uf0f0➱➲➳➴➵➶➷➸➹➺➻➼➽➾";

    // Each place, written as the character Latin text has there, before what stands in it
    private const string WingdingsPairs =
        "!✏\"✂#✁(☎)✆*✉6⌛7⌨>✇?✍A✌E☜F☞G☝H☟J☺L☹N☠Q✈R☼T❄X✠Y✡Z☪[☯l●m❍n■o□q❑r❒s◆t◆u◆v❖w◆x⌧z⌘{❀|✿}❝~❞"
        + "\u0080⓪\u0081①\u0082②\u0083③\u0084④\u0085⑤\u0086⑥\u0087⑦\u0088⑧\u0089⑨\u008a⑩"
        + "\u008b⓿\u008c❶\u008d❷\u008e❸\u008f❹\u0090❺\u0091❻\u0092❼\u0093❽\u0094❾\u0095❿"
        + "\u009e·\u009f•\u00a7▪\u00a8□\u00aa✦\u00ab★\u00d8➢\u00dc➲\u00df←\u00e0→\u00e1↑\u00e2↓\u00e8➔"
        + "\u00ef⇦\u00f0⇨\u00f1⇧\u00f2⇩\u00fb✘\u00fc✔\u00fd☒\u00fe☑";

    private const string Wingdings2Pairs = "O✗P✓Q☒R☑S☒T☒\u00a3☐";

    // Of OpenOffice, whose places are its own
    private const string OpenPairs = "\ue085>\ue09e(\ue09f)\ue0c1λ";

    private static readonly FrozenDictionary<char, char> Symbol =
        Lined(SymbolLow, ' ', SymbolHigh, '\u00a0');

    private static readonly FrozenDictionary<char, char> Zapf = Lined(ZapfLow, '!', ZapfHigh, '\u00a1');

    private static readonly FrozenDictionary<char, char> Wingdings = Paired(WingdingsPairs);

    private static readonly FrozenDictionary<char, char> Wingdings2 = Paired(Wingdings2Pairs);

    private static readonly FrozenDictionary<char, char> Open = Paired(OpenPairs);

    /// <summary>
    /// What a letter shows; one of an unknown font or place stays, so nothing is lost.
    /// </summary>
    public static string TextOf(Letter letter)
    {
        if (letter.Value is not [var character]) return letter.Value;

        var isOwn = character is >= FirstOwn and <= LastOwn;
        var place = isOwn ? (char)(character - FirstOwn) : character;
        var places = PlacesOf(letter.FontName ?? "", isOwn || char.IsAsciiLetter(place));

        return places?.TryGetValue(place, out var shown) == true
            ? shown.ToString()
            : letter.Value;
    }

    private static FrozenDictionary<char, char>? PlacesOf(string font, bool isOwnOrLatin)
    {
        if (Names("OpenSymbol") || Names("StarSymbol")) return Open;
        if (Names("Wingdings2") || Names("Wingdings-2") || Names("Wingdings 2")) return Wingdings2;
        if (Names("Wingdings3") || Names("Wingdings-3") || Names("Wingdings 3")) return null;
        if (Names("Wingdings")) return Wingdings;
        if (Names("Dingbats")) return Zapf;

        // It has no Latin letters, its other characters PdfPig has read
        var name = font[(font.IndexOf('+') + 1)..];
        return isOwnOrLatin && (name == "Symbol" || name.StartsWith("SymbolMT") || name.StartsWith("Symbol,"))
            ? Symbol
            : null;

        bool Names(string name) => font.Contains(name, StringComparison.OrdinalIgnoreCase);
    }

    private static FrozenDictionary<char, char> Lined(string low, char firstLow, string high, char firstHigh)
    {
        var lows = low.Select((shown, index) => (Place: (char)(firstLow + index), Shown: shown));
        var highs = high.Select((shown, index) => (Place: (char)(firstHigh + index), Shown: shown));

        return lows
            .Concat(highs)
            .ToFrozenDictionary(pair => pair.Place, pair => pair.Shown);
    }

    private static FrozenDictionary<char, char> Paired(string pairs) =>
        pairs
            .Chunk(2)
            .ToFrozenDictionary(pair => pair[0], pair => pair[1]);
}
