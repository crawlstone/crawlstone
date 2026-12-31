using System.Globalization;
using Crawlstone.Ui.DataDisplay.Tables;
using Crawlstone.Ui.Tests.DataDisplay.Support;
using Microsoft.AspNetCore.Components.Web;

namespace Crawlstone.Ui.Tests.DataDisplay.Tables;

public class DataTableColumnTests : DataDisplayTestBase
{
    [Fact]
    public void Given_A_Format_Each_Value_Is_Written_With_It_In_The_Current_Culture()
    {
        // Arrange
        var expected = DataDisplay.Jobs.Select(job => job.Number.ToString("N0", CultureInfo.CurrentCulture));

        // Act
        var cut = RenderColumn(column => column
            .Add(number => number.Title, DataDisplay.HostTitle)
            .Add(number => number.Value, job => job.Number)
            .Add(number => number.Format, "N0"));

        // Assert
        cut.FirstCells().Should().Equal(expected);
    }

    [Fact]
    public void Given_A_Template_Each_Cell_Renders_It_With_Its_Row()
    {
        // Act
        var cut = RenderColumn(column => column
            .Add(host => host.Title, DataDisplay.HostTitle)
            .Add(host => host.Template, job => $"<strong>{job.Host}</strong>"));

        // Assert
        cut.Texts("tbody td strong").Should().Equal(DataDisplay.Jobs.Select(job => job.Host));
    }

    [Theory]
    [InlineData(DataTableAlign.Start, "start")]
    [InlineData(DataTableAlign.Center, "center")]
    [InlineData(DataTableAlign.End, "end")]
    public void Given_An_Alignment_Its_Header_And_Cells_Carry_It(DataTableAlign align, string expected)
    {
        // Act
        var cut = RenderColumn(column => column
            .Add(pages => pages.Title, DataDisplay.PagesTitle)
            .Add(pages => pages.Value, job => job.Pages)
            .Add(pages => pages.Align, align));

        // Assert
        cut.Find("thead th").GetAttribute("data-align").Should().Be(expected);
        cut.FindAll(".data-table-body td").Should().AllSatisfy(cell => cell.GetAttribute("data-align").Should().Be(expected));
    }

    [Fact]
    public void Given_A_Width_Its_Column_Takes_That_Share_Of_The_Table()
    {
        // Act
        var cut = RenderColumn(column => column
            .Add(host => host.Title, DataDisplay.HostTitle)
            .Add(host => host.Value, job => job.Host)
            .Add(host => host.Width, 37.5));

        // Assert
        cut.Find("colgroup col").GetAttribute("style").Should().Be("width: 37.5%");
    }

    [Fact]
    public void Given_No_Width_Its_Column_Shares_What_Is_Left()
    {
        // Act
        var cut = RenderColumn(HostColumn());

        // Assert
        cut.Find("colgroup col").HasAttribute("style").Should().BeFalse();
    }

    [Fact]
    public void Given_A_Class_And_Attributes_They_Land_On_Its_Header_Cell_Alone()
    {
        // Act
        var cut = RenderColumn(column => column
            .Add(host => host.Title, DataDisplay.HostTitle)
            .Add(host => host.Value, job => job.Host)
            .Add(host => host.Class, "host-column")
            .AddUnmatched("data-column", "host"));

        // Assert
        cut.Find("thead th").ClassList.Should().Equal("data-table-head", "host-column");
        cut.Find("thead th").GetAttribute("data-column").Should().Be("host");

        cut.FindAll("tbody td.host-column, tbody td[data-column]").Should().BeEmpty();
    }

    [Fact]
    public void Given_A_Cell_Class_It_Lands_On_Each_Of_Its_Cells()
    {
        // Act
        var cut = RenderColumn(column => column
            .Add(host => host.Title, DataDisplay.HostTitle)
            .Add(host => host.Value, job => job.Host)
            .Add(host => host.CellClass, "mono"));

        // Assert
        cut.FindAll(".data-table-body td").Should().HaveCount(DataDisplay.Jobs.Count);
        cut.FindAll(".data-table-body td").Should().AllSatisfy(cell => cell.ClassList.Should().Equal("data-table-cell", "mono"));
        cut.Find("thead th").ClassList.Should().Equal("data-table-head");
    }

    [Fact]
    public async Task Given_A_Sort_Key_A_Sort_By_The_Column_Carries_The_Key_Instead_Of_The_Title()
    {
        // Arrange
        var sorts = new List<DataTableSort?>();

        var cut = Render<DataTable<JobRow>>(parameters => parameters
            .Add(table => table.Label, DataDisplay.TableLabel)
            .Add(table => table.Items, DataDisplay.Jobs)
            .Add(table => table.SortChanged, sorts.Add)
            .Add<DataTableColumn<JobRow>>(table => table.Columns, column => column
                .Add(pages => pages.Title, DataDisplay.PagesTitle)
                .Add(pages => pages.Value, job => job.Pages)
                .Add(pages => pages.Sortable, true)
                .Add(pages => pages.SortKey, "pages")));

        // Act
        await cut.SortButton(DataDisplay.PagesTitle).ClickAsync(new MouseEventArgs());

        // Assert
        sorts.Should().Equal(new DataTableSort("pages", DataTableSortDirection.Ascending));
    }

    [Fact]
    public void Given_No_Table_Around_It_It_Says_Where_It_Belongs()
    {
        // Act & Assert
        var render = () => Render<DataTableColumn<JobRow>>(HostColumn());
        render.Should().Throw<InvalidOperationException>().WithMessage("*DataTable*");
    }

    private IRenderedComponent<DataTable<JobRow>> RenderColumn(
        Action<ComponentParameterCollectionBuilder<DataTableColumn<JobRow>>> column) =>
        Render<DataTable<JobRow>>(parameters => parameters
            .Add(table => table.Label, DataDisplay.TableLabel)
            .Add(table => table.Items, DataDisplay.Jobs)
            .Add(table => table.Columns, column));
}
