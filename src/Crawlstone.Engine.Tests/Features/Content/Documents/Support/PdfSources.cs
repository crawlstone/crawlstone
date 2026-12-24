using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace Crawlstone.Engine.Tests.Features.Content.Documents.Support;

// Documents as a writer makes them, on A4 pages of 595 by 842 points
public sealed class PdfSources
{
    public const double Left = 72;

    public const double Body = 11;

    // A picture of one pixel
    private const string Pixel =
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";

    private readonly PdfDocumentBuilder _document = new();

    private readonly PdfDocumentBuilder.AddedFont _regular;

    private readonly PdfDocumentBuilder.AddedFont _bold;

    private readonly PdfDocumentBuilder.AddedFont _fixed;

    private readonly List<string> _words = [];

    private PdfPageBuilder _page = null!;

    public PdfSources()
    {
        _regular = _document.AddStandard14Font(Standard14Font.Helvetica);
        _bold = _document.AddStandard14Font(Standard14Font.HelveticaBold);
        _fixed = _document.AddStandard14Font(Standard14Font.Courier);
        Page();
    }

    /// <summary>Every word written so far, however often.</summary>
    public IReadOnlyList<string> Words => _words;

    public PdfSources Page()
    {
        _page = _document.AddPage(PageSize.A4);
        return this;
    }

    public PdfSources Information(string title, string author)
    {
        _document.DocumentInformation.Title = title;
        _document.DocumentInformation.Author = author;
        return this;
    }

    public PdfSources Line(string text, double top, double left = Left, double size = Body) =>
        Write(text, top, left, size, _regular);

    public PdfSources Bold(string text, double top, double left = Left) => Write(text, top, left, Body, _bold);

    public PdfSources Code(string text, double top, double left = Left) => Write(text, top, left, Body, _fixed);

    /// <summary>Lines below each other, as far apart as those of a paragraph.</summary>
    public PdfSources Lines(double top, double left, params string[] lines)
    {
        for (var index = 0; index < lines.Length; index++)
        {
            Line(lines[index], top + index * 1.2 * Body, left);
        }

        return this;
    }

    public PdfSources Rule(double top, double left, double right)
    {
        _page.DrawLine(At(left, top), At(right, top));
        return this;
    }

    public PdfSources Stroke(double left, double top, double bottom)
    {
        _page.DrawLine(At(left, top), At(left, bottom));
        return this;
    }

    public PdfSources Box(double left, double top, double right, double bottom) =>
        Rule(top, left, right)
            .Rule(bottom, left, right)
            .Stroke(left, top, bottom)
            .Stroke(right, top, bottom);

    public PdfSources Link(string address, double top, double left, double right)
    {
        _page.AddLink(address, new PdfRectangle(At(left, top + 3), At(right, top - Body)));
        return this;
    }

    public PdfSources Image()
    {
        _page.AddPng(Convert.FromBase64String(Pixel), new PdfRectangle(0, 0, 595, 842));
        return this;
    }

    public byte[] Build() => _document.Build();

    // Measured from the top of the page, where a reader starts
    private static PdfPoint At(double left, double top) => new(left, 842 - top);

    private PdfSources Write(string text, double top, double left, double size, PdfDocumentBuilder.AddedFont font)
    {
        _page.AddText(text, size, At(left, top), font);
        _words.AddRange(text.Split(' '));
        return this;
    }
}
