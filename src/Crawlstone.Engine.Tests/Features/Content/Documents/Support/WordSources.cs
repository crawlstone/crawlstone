using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace Crawlstone.Engine.Tests.Features.Content.Documents.Support;

// Word documents with the styles and lists the tests need, written with the Open XML SDK
public static class WordSources
{
    // As a German Word names it; only its outline level says that it is a heading
    public const string Heading = "berschrift1";

    // Based on the heading above, and nothing else
    public const string OwnHeading = "Kapitel";

    public const int Bullets = 1;

    public const int Numbers = 2;

    // Numbered 1, 1.1, and so on
    public const int Chapters = 3;

    // Of the same kind as the numbers, but it starts with 5
    public const int Restarted = 4;

    public static byte[] Of(params OpenXmlElement[] blocks) => Of(_ => { }, blocks);

    /// <summary>A document with these blocks, whose other parts the caller adds first.</summary>
    public static byte[] Of(Action<MainDocumentPart> prepare, params OpenXmlElement[] blocks)
    {
        using var file = new MemoryStream();

        using (var document = WordprocessingDocument.Create(file, WordprocessingDocumentType.Document))
        {
            document.PackageProperties.Title = "Pump manual";
            document.PackageProperties.Creator = "Jo Example";

            var main = document.AddMainDocumentPart();
            main.AddNewPart<StyleDefinitionsPart>().Styles = NewStyles();
            main.AddNewPart<NumberingDefinitionsPart>().Numbering = NewNumbering();
            prepare(main);
            main.Document = new Document(new Body(blocks));
        }

        return file.ToArray();
    }

    public static Paragraph Text(string text) => Line(Words(text));

    public static Paragraph Line(params OpenXmlElement[] inline) => new(inline);

    public static Run Words(string text, params OpenXmlElement[] properties)
    {
        var run = new Run(new RunProperties(properties));
        run.Append(new Text(text) { Space = SpaceProcessingModeValues.Preserve });
        return run;
    }

    public static Paragraph Styled(string style, string text)
    {
        var properties = new ParagraphProperties(new ParagraphStyleId { Val = style });
        return new Paragraph(properties, Words(text));
    }

    public static Paragraph Item(int list, int level, string text)
    {
        var numbering = new NumberingProperties(
            new NumberingLevelReference { Val = level },
            new NumberingId { Val = list });

        return new Paragraph(new ParagraphProperties(numbering), Words(text));
    }

    public static TableCell Cell(string text, params OpenXmlElement[] properties) =>
        new(new TableCellProperties(properties), Text(text));

    private static Styles NewStyles() =>
        new(
            NewStyle(Heading, "heading 1", new OutlineLevel { Val = 0 }),
            NewStyle(OwnHeading, "Kapitel", new BasedOn { Val = Heading }),
            NewStyle("Kreis", "Kreis", new BasedOn { Val = "Kreis" }));

    private static Style NewStyle(string id, string name, params OpenXmlElement[] rest)
    {
        var style = new Style(new StyleName { Val = name })
        {
            StyleId = id,
            Type = StyleValues.Paragraph
        };

        style.Append(rest.Where(part => part is BasedOn));
        if (rest.OfType<OutlineLevel>().FirstOrDefault() is { } outline)
            style.Append(new StyleParagraphProperties(outline));

        return style;
    }

    private static Numbering NewNumbering() =>
        new(
            Kind(Bullets, NumberFormatValues.Bullet, _ => "•"),
            Kind(Numbers, NumberFormatValues.Decimal, level => $"%{level + 1}."),
            Kind(Chapters, NumberFormatValues.Decimal, level => level == 0 ? "%1." : "%1.%2"),
            List(Bullets, Bullets),
            List(Numbers, Numbers),
            List(Chapters, Chapters),
            List(Restarted, Numbers, new LevelOverride(new StartOverrideNumberingValue { Val = 5 }) { LevelIndex = 0 }));

    private static AbstractNum Kind(int id, NumberFormatValues format, Func<int, string> text)
    {
        var levels = Enumerable
            .Range(0, 2)
            .Select(LevelAt);

        return new AbstractNum(levels) { AbstractNumberId = id };

        Level LevelAt(int level) =>
            new(
                new StartNumberingValue { Val = 1 },
                new NumberingFormat { Val = format },
                new LevelText { Val = text(level) })
            {
                LevelIndex = level
            };
    }

    private static NumberingInstance List(int id, int kind, params OpenXmlElement[] rest)
    {
        var list = new NumberingInstance(new AbstractNumId { Val = kind }) { NumberID = id };
        list.Append(rest);
        return list;
    }
}
