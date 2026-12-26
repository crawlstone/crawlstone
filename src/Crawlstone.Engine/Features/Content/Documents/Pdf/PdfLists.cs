namespace Crawlstone.Engine.Features.Content.Documents.Pdf;

/// <summary>
/// Writes the lists open on a page, each nested in the one before it.
/// </summary>
public sealed class PdfLists(DocumentHtml html)
{
    // Items this close, in points, are of the same list
    private const double Tolerance = 6;

    private readonly Stack<OpenList> _open = [];

    public bool IsOpen => _open.Count > 0;

    /// <summary>
    /// Where the text of the last item starts.
    /// </summary>
    public double TextLeft { get; private set; }

    /// <summary>
    /// Opens the item of a line, in the list that stands as far in as the line does.
    /// </summary>
    public void Item(PdfLine line, PdfMarker marker)
    {
        while (_open.TryPeek(out var inner) && inner.Left > line.Left + Tolerance)
        {
            CloseOne();
        }

        if (_open.TryPeek(out var list) && list.Left >= line.Left - Tolerance)
        {
            html.Raw("</li>\n");
            if (!list.Continues(marker)) Replace(line, marker);
        }
        else
        {
            Open(line, marker);
        }

        _open.Peek().Number = marker.Number;
        TextLeft = line.Words[1].Left;
        html.Raw("<li>");
    }

    public void Close()
    {
        while (_open.Count > 0)
        {
            CloseOne();
        }
    }

    private void Replace(PdfLine line, PdfMarker marker)
    {
        html.Raw($"</{_open.Pop().Name}>\n");
        Open(line, marker);
    }

    private void Open(PdfLine line, PdfMarker marker)
    {
        var name = marker.Number is null ? "ul" : "ol";

        html.Raw(marker.Number is > 1 and var number ? $"\n<ol start=\"{number}\">" : $"\n<{name}>");
        _open.Push(new OpenList(name, line.Left));
    }

    private void CloseOne() => html.Raw($"</li></{_open.Pop().Name}>\n");

    private sealed record OpenList(string Name, double Left)
    {
        public int? Number { get; set; }

        // A number that does not follow starts a list of its own
        public bool Continues(PdfMarker marker) => marker.Number == (Number is null ? null : Number + 1);
    }
}
