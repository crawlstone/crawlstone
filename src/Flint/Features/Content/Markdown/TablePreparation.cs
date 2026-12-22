using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Flint.Features.Content.Dom;

namespace Flint.Features.Content.Markdown;

// Every data table gets one header row and full rows; a table used for layout is unwrapped
public static class TablePreparation
{
    public static void Prepare(IElement body, PageBudget budget)
    {
        var elements = body.Elements(budget.Token);
        var structures = Descendants.Of(elements.Where(IsStructure));
        var tables = elements.OfType<IHtmlTableElement>().ToList();
        var layouts = tables.Where(table => structures.AnyIn(table) || IsLayout(table)).ToHashSet();

        // Innermost first, so an outer table takes the finished inner one
        foreach (var table in tables.AsEnumerable().Reverse())
        {
            budget.Token.ThrowIfCancellationRequested();
            if (layouts.Contains(table) || !TryRebuild(table, budget)) Unwrap(table);
        }
    }

    private static bool IsLayout(IHtmlTableElement table) =>
        table.GetAttribute("role") is "presentation" or "none"
        || table.Rows.Sum(row => row.Cells.Length) <= 1;

    private static bool IsStructure(IElement element) =>
        element.LocalName is "table" or "h1" or "h2" or "h3" or "h4" or "h5" or "h6";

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

    private static bool TryRebuild(IHtmlTableElement table, PageBudget budget)
    {
        var rows = table.Rows.OfType<IElement>().ToList();
        var hasHeader = IsHeader(rows[0]);
        if (TableGrid.Of(rows, budget) is not { } grid) return false;

        var owner = table.Owner!;
        var head = owner.CreateElement("thead");
        var body = owner.CreateElement("tbody");
        var caption = table.Caption;

        head.AppendChild(CreateRow(owner, "th", hasHeader ? grid[0] : new INode?[grid[0].Count], budget));

        foreach (var cells in grid.Skip(hasHeader ? 1 : 0))
        {
            body.AppendChild(CreateRow(owner, "td", cells, budget));
        }

        table.TextContent = "";
        if (caption is not null) table.AppendChild(caption);
        table.AppendChild(head);
        table.AppendChild(body);
        return true;
    }

    private static bool IsHeader(IElement row) =>
        row.ParentElement?.LocalName == "thead" || row.Children.All(cell => cell.LocalName == "th");

    private static IElement CreateRow(
        IDocument owner, string name, IReadOnlyList<INode?> cells, PageBudget budget)
    {
        var row = owner.CreateElement("tr");

        foreach (var cell in cells)
        {
            row.AppendChild(CreateCell(owner, name, cell, budget));
        }

        return row;
    }

    private static IElement CreateCell(IDocument owner, string name, INode? source, PageBudget budget)
    {
        var cell = owner.CreateElement(name);
        if (source is not IElement content) return cell;

        content.MoveChildrenTo(cell);
        CellFlattening.Flatten(cell, budget);
        return cell;
    }
}
