using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Presentation;
using Drawing = DocumentFormat.OpenXml.Drawing;

namespace Crawlstone.Engine.Content.Documents.PowerPoint;

/// <summary>
/// Writes slides as HTML, what lies on them in the order the file has it.
/// </summary>
public sealed class PowerPointWriter(DocumentHtml html)
{
    /// <summary>
    /// Whether a slide showed something that is neither text nor a table.
    /// </summary>
    public bool HasLeftOut { get; private set; }

    public void Write(SlidePart slide, int number)
    {
        var shapes = ShapesOf(slide.Slide);
        var title = shapes.OfType<Shape>().FirstOrDefault(IsTitle);
        var heading = title is null ? "" : string.Join(' ', LinesOf(title.TextBody));

        html.Element("h2", heading.Length > 0 ? heading : $"Slide {number}");

        foreach (var shape in shapes.Where(shape => shape != title))
        {
            if (shape is GraphicFrame frame) Write(frame);
            else if (shape is Shape text && !IsFurniture(text)) WriteLines(text);
        }

        WriteNotes(slide.NotesSlidePart?.NotesSlide);
    }

    private void Write(GraphicFrame frame)
    {
        if (frame.Descendants<Drawing.Table>().FirstOrDefault() is not { } table)
        {
            HasLeftOut = true;
            return;
        }

        html.Raw("<table>\n");

        foreach (var (index, row) in table.Elements<Drawing.TableRow>().Index())
        {
            html.Raw("<tr>");

            foreach (var cell in row.Elements<Drawing.TableCell>())
            {
                html.Element(index == 0 ? "th" : "td", string.Join(' ', LinesOf(cell.TextBody)));
            }

            html.Raw("</tr>\n");
        }

        html.Raw("</table>\n");
    }

    private void WriteNotes(NotesSlide? notes)
    {
        var texts = ShapesOf(notes)
            .OfType<Shape>()
            .Where(shape => KindOf(shape) == PlaceholderValues.Body)
            .Where(shape => LinesOf(shape.TextBody).Any())
            .ToList();
        if (texts.Count == 0) return;

        html.Raw("<p><strong>Notes</strong></p>\n");
        texts.ForEach(WriteLines);
    }

    private void WriteLines(Shape shape)
    {
        foreach (var line in LinesOf(shape.TextBody))
        {
            html.Element("p", line);
        }
    }

    // Groups included. What newer versions draw has a stand-in for older ones, which would say it twice
    private static IReadOnlyList<OpenXmlElement> ShapesOf(OpenXmlPartRootElement? slide) =>
    [
        .. (slide?.Descendants() ?? [])
            .Where(element => element is Shape or GraphicFrame)
            .Where(element => !element.Ancestors<AlternateContentFallback>().Any())
    ];

    private static IEnumerable<string> LinesOf(OpenXmlElement? text) =>
        (text?.Elements<Drawing.Paragraph>() ?? [])
            .Select(paragraph => string.Concat(paragraph.ChildElements.Select(TextOf)).Trim())
            .Where(line => line.Length > 0);

    private static string TextOf(OpenXmlElement part) =>
        part switch
        {
            Drawing.Run run => run.Text?.Text ?? "",
            Drawing.Field field => field.Text?.Text ?? "",
            Drawing.Break => " ",
            _ => ""
        };

    private static bool IsTitle(Shape shape)
    {
        var kind = KindOf(shape);

        return kind == PlaceholderValues.Title || kind == PlaceholderValues.CenteredTitle;
    }

    // The same on every slide
    private static bool IsFurniture(Shape shape)
    {
        var kind = KindOf(shape);

        return kind == PlaceholderValues.SlideNumber
            || kind == PlaceholderValues.DateAndTime
            || kind == PlaceholderValues.Footer
            || kind == PlaceholderValues.Header;
    }

    private static PlaceholderValues? KindOf(Shape shape) =>
        shape.NonVisualShapeProperties
            ?.ApplicationNonVisualDrawingProperties
            ?.PlaceholderShape
            ?.Type
            ?.Value;
}
