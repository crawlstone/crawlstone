using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Presentation;
using Drawing = DocumentFormat.OpenXml.Drawing;

namespace Crawlstone.Engine.Tests.Content.Documents.Support;

// The least a presentation is made of, written with the Open XML SDK
public static class PowerPointSources
{
    public static byte[] Of(params OpenXmlElement[][] slides)
    {
        using var file = new MemoryStream();

        using (var document = PresentationDocument.Create(file, PresentationDocumentType.Presentation))
        {
            var main = document.AddPresentationPart();
            var list = new SlideIdList();

            foreach (var (index, shapes) in slides.Index())
            {
                var part = main.AddNewPart<SlidePart>();
                part.Slide = new Slide(Tree(shapes.Where(shape => shape is not NotesText)));
                AddNotes(part, shapes.OfType<NotesText>());
                list.Append(NewSlide((uint)index + 256, main.GetIdOfPart(part)));
            }

            main.Presentation = new Presentation(list);
        }

        return file.ToArray();
    }

    public static Shape Text(PlaceholderValues? kind, params string[] lines)
    {
        var body = new TextBody(new Drawing.BodyProperties());
        body.Append(lines.Select(line => new Drawing.Paragraph(new Drawing.Run(new Drawing.Text(line)))));

        return new Shape(PropertiesOf(kind), new ShapeProperties(), body);
    }

    public static GraphicFrame Table(params string[][] rows)
    {
        var table = new Drawing.Table(rows.Select(row => new Drawing.TableRow(row.Select(CellOf))));
        return Frame(table);
    }

    // What a chart leaves in the slide itself
    public static GraphicFrame Chart() => Frame();

    // A shape of a newer version, and the same as an older one shows it
    public static AlternateContent WithStandIn(string text) =>
        new(
            new AlternateContentChoice(Text(null, text)) { Requires = "p14" },
            new AlternateContentFallback(Text(null, text)));

    public static OpenXmlElement Notes(string text) => new NotesText(text);

    private static GraphicFrame Frame(params OpenXmlElement[] content) =>
        new(new Drawing.Graphic(new Drawing.GraphicData(content)));

    private static Drawing.TableCell CellOf(string text) =>
        new(new Drawing.TextBody(new Drawing.Paragraph(new Drawing.Run(new Drawing.Text(text)))));

    private static void AddNotes(SlidePart slide, IEnumerable<NotesText> notes)
    {
        foreach (var note in notes)
        {
            slide.AddNewPart<NotesSlidePart>().NotesSlide =
                new NotesSlide(Tree([Text(PlaceholderValues.Body, note.Said), Text(PlaceholderValues.SlideNumber, "9")]));
        }
    }

    private static CommonSlideData Tree(IEnumerable<OpenXmlElement> shapes) => new(new ShapeTree(shapes));

    private static NonVisualShapeProperties PropertiesOf(PlaceholderValues? kind)
    {
        var application = new ApplicationNonVisualDrawingProperties();
        if (kind is { } known) application.PlaceholderShape = new PlaceholderShape { Type = known };

        return new NonVisualShapeProperties(application);
    }

    private static SlideId NewSlide(uint number, string id) =>
        new()
        {
            Id = number,
            RelationshipId = id
        };

    private sealed class NotesText(string said) : OpenXmlUnknownElement("notes")
    {
        public string Said => said;
    }
}
