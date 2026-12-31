using AngleSharp.Dom;
using Crawlstone.Ui.DataDisplay.Tables;

namespace Crawlstone.Ui.Tests.DataDisplay.Support;

public static class DataTableExtensions
{
    extension(IRenderedComponent<DataTable<JobRow>> cut)
    {
        public IReadOnlyList<string> HeaderTitles() =>
        [
            .. cut
                .FindAll("thead th")
                .Select(header => header.TextContent.Trim())
        ];

        // The rows that show items, without the skeleton rows of a loading or pending state
        public IReadOnlyList<IElement> Rows() => cut.FindAll("tbody tr.data-table-row:not([aria-hidden])");

        public IReadOnlyList<string> CellsOf(IElement row) =>
        [
            .. row
                .QuerySelectorAll("td")
                .Select(cell => cell.TextContent.Trim())
        ];

        public IReadOnlyList<string> FirstCells() =>
        [
            .. cut
                .Rows()
                .Select(row => cut.CellsOf(row)[0])
        ];

        public IElement Header(string title) =>
            cut.FindAll("thead th").Single(header => header.TextContent.Trim() == title);

        public IElement SortButton(string title) => cut.Header(title).QuerySelector("button")!;

        public string? SortIcon(string title) => cut.SortButton(title).QuerySelector("svg")!.GetAttribute("data-icon");

        public bool Settled() => cut.FindAll(".data-table-body tr[aria-hidden]").Count == 0;

        // The rows that stand in for rows whose page is still loading
        public int SkeletonRows() => cut.FindAll(".data-table-body tr.data-table-row[aria-hidden]").Count;
    }
}
