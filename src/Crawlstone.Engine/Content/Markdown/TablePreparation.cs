using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Crawlstone.Engine.Content.Dom;
using Crawlstone.Engine.Content.Pipeline;

namespace Crawlstone.Engine.Content.Markdown;

/// <summary>
/// Gives every data table one header row and full rows, and unwraps layout tables.
/// </summary>
public static class TablePreparation
{
    private const string Blocks = "p,div,h1,h2,h3,h4,h5,h6,ul,ol,table,pre";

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
        || table.Rows.Sum(row => row.Cells.Length) <= 1
        || (table.Rows.Length == 1 && table.Rows[0].Cells.All(cell => cell.LocalName == "td"));

    private static bool IsStructure(IElement element) =>
        element.LocalName is "table" or "h1" or "h2" or "h3" or "h4" or "h5" or "h6";

    // Each cell becomes a block of its own, in reading order
    private static void Unwrap(IHtmlTableElement table)
    {
        var blocks = table.Owner!.CreateElement("div");
        if (table.Caption is { } caption) blocks.AppendChild(caption.Rename("div"));

        foreach (var row in table.Rows.ToList())
        {
            AppendRow(row, blocks);
        }

        table.Parent?.ReplaceChild(blocks, table);
    }

    private static void AppendRow(IHtmlTableRowElement row, IElement blocks)
    {
        var cells = row.Cells.OfType<IElement>().ToList();
        var isLabelled = cells is [{ LocalName: "th" }, { LocalName: "td" }];

        foreach (var cell in cells)
        {
            blocks.AppendChild(cell.Rename("div"));
        }

        if (isLabelled) JoinLabel(blocks);
    }

    // "Area" and "604 km²" of an infobox are one line, its label in bold
    private static void JoinLabel(IElement blocks)
    {
        var value = blocks.LastElementChild!;
        var label = value.PreviousElementSibling!;
        var line = blocks.Owner!.CreateElement("div");
        var name = blocks.Owner!.CreateElement("strong");
        if (label.QuerySelector(Blocks) is null)
            label.MoveChildrenTo(name);
        else
            name.TextContent = SpacedText.Of(label.TextContent);
        label.Remove();

        line.AppendChild(name);
        line.AppendChild(blocks.Owner!.CreateTextNode(" "));
        value.MoveChildrenTo(line);
        blocks.ReplaceChild(line, value);
    }

    private static bool TryRebuild(IHtmlTableElement table, PageBudget budget)
    {
        // An empty row above the header would be taken for it
        var rows = table.Rows
            .OfType<IElement>()
            .SkipWhile(row => row.ChildElementCount == 0)
            .ToList();
        var hasHeader = IsHeader(rows[0]);
        if (TableGrid.Of(rows, budget) is not { } grid) return false;

        var owner = table.Owner!;
        var head = owner.CreateElement("thead");
        var body = owner.CreateElement("tbody");
        var caption = table.Caption;

        head.AppendChild(CreateRow(owner, "th", hasHeader ? grid[0] : new INode?[grid[0].Count], budget));

        foreach (var cells in grid.Skip(hasHeader ? 1 : 0).Where(cells => !cells.All(IsBlank)))
        {
            body.AppendChild(CreateRow(owner, "td", cells, budget));
        }

        table.TextContent = "";
        if (caption is not null) table.AppendChild(caption);
        table.AppendChild(head);
        table.AppendChild(body);
        return true;
    }

    // A whole row of these only keeps others apart
    private static bool IsBlank(INode? cell) =>
        cell is null
        || (string.IsNullOrWhiteSpace(cell.TextContent) && ((IElement)cell).QuerySelector("img,input") is null);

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
