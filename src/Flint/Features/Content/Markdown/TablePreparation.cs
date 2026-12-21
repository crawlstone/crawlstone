using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.Markdown;

// Every data table gets one header row and full rows; a table used for layout is unwrapped
public static class TablePreparation
{
    public static void Prepare(IElement body, CancellationToken cancellationToken)
    {
        var tables = body
            .Elements(cancellationToken)
            .OfType<IHtmlTableElement>()
            .ToList();
        var layouts = tables.Where(IsLayout).ToHashSet();

        // Innermost first, so an outer table takes the finished inner one
        foreach (var table in tables.AsEnumerable().Reverse())
        {
            if (layouts.Contains(table))
                Unwrap(table);
            else
                Rebuild(table, cancellationToken);
        }
    }

    private static bool IsLayout(IHtmlTableElement table) =>
        table.GetAttribute("role") is "presentation" or "none"
        || table.QuerySelector("table,h1,h2,h3,h4,h5,h6") is not null
        || table.Rows.Sum(row => row.Cells.Length) <= 1;

    // Each cell becomes a block of its own, in reading order
    private static void Unwrap(IHtmlTableElement table)
    {
        var blocks = table.Owner!.CreateElement("div");
        var parts = table.Rows.SelectMany(row => row.Cells.OfType<IElement>()).ToList();
        if (table.Caption is { } caption) parts.Insert(0, caption);

        foreach (var part in parts)
        {
            blocks.AppendChild(part.Rename("div"));
        }

        table.Parent?.ReplaceChild(blocks, table);
    }

    private static void Rebuild(IHtmlTableElement table, CancellationToken cancellationToken)
    {
        var rows = table.Rows.OfType<IElement>().ToList();
        var hasHeader = IsHeader(rows[0]);
        var grid = TableGrid.Of(rows, cancellationToken);
        var owner = table.Owner!;
        var head = owner.CreateElement("thead");
        var body = owner.CreateElement("tbody");
        var caption = table.Caption;

        head.AppendChild(CreateRow(owner, "th", hasHeader ? grid[0] : new INode?[grid[0].Count]));

        foreach (var cells in grid.Skip(hasHeader ? 1 : 0))
        {
            body.AppendChild(CreateRow(owner, "td", cells));
        }

        table.TextContent = "";
        if (caption is not null) table.AppendChild(caption);
        table.AppendChild(head);
        table.AppendChild(body);
    }

    private static bool IsHeader(IElement row) =>
        row.ParentElement?.LocalName == "thead" || row.Children.All(cell => cell.LocalName == "th");

    private static IElement CreateRow(IDocument owner, string name, IReadOnlyList<INode?> cells)
    {
        var row = owner.CreateElement("tr");

        foreach (var cell in cells)
        {
            row.AppendChild(CreateCell(owner, name, cell));
        }

        return row;
    }

    private static IElement CreateCell(IDocument owner, string name, INode? source)
    {
        var cell = owner.CreateElement(name);
        if (source is not IElement content) return cell;

        while (content.FirstChild is { } child)
        {
            cell.AppendChild(child);
        }

        CellFlattening.Flatten(cell);
        return cell;
    }
}
