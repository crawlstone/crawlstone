using AngleSharp.Dom;
using Crawlstone.Ui.DataDisplay.Tables;

namespace Crawlstone.Tests.Testing.Design.DataDisplay;

public static class DataTableExtensions
{
    extension(IRenderedComponent<DataTable<JobRow>> cut)
    {
        // The rows that show items, without the skeleton rows of a loading or pending state
        public IReadOnlyList<IElement> Rows() => cut.FindAll("tbody tr.data-table-row:not([aria-hidden])");

        public IElement Header(string title) =>
            cut.FindAll("thead th").Single(header => header.TextContent.Trim() == title);
    }
}
