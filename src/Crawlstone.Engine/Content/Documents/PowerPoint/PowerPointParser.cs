using Crawlstone.Engine.Content.Documents.Office;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Presentation;
using Drawing = DocumentFormat.OpenXml.Drawing;

namespace Crawlstone.Engine.Content.Documents.PowerPoint;

/// <summary>
/// Reads a PowerPoint presentation: a heading, the text, the tables and the speaker notes of each slide.
/// </summary>
public static class PowerPointParser
{
    public static ParsedDocument Parse(Stream body, int maxSlides)
    {
        using var package = OfficePackage.Open(body);
        using var document = PresentationDocument.Open(package, OfficePackage.Settings);
        if (document.PresentationPart is not { Presentation: { } presentation } main) throw OfficePackage.WithoutText();

        var slides = (presentation.SlideIdList?.Elements<SlideId>() ?? [])
            .Select(slide => slide.RelationshipId?.Value)
            .OfType<string>()
            .ToList();
        var html = new DocumentHtml();
        var writer = new PowerPointWriter(html);

        foreach (var (index, id) in slides.Take(maxSlides).Index())
        {
            if (main.GetPartById(id) is SlidePart slide) writer.Write(slide, index + 1);
        }

        var metadata = OfficePackage.MetadataOf(document) with
        {
            PageCount = slides.Count,
            PagesRead = Math.Min(slides.Count, maxSlides)
        };

        return new ParsedDocument(html.ToString(), metadata, [.. WarningsOf(slides.Count, maxSlides, writer)]);
    }

    private static IEnumerable<string> WarningsOf(int slides, int maxSlides, PowerPointWriter writer)
    {
        if (slides > maxSlides) yield return $"Only the first {maxSlides} of {slides} slides were read.";
        if (writer.HasLeftOut) yield return "Charts and diagrams were left out.";
    }
}
