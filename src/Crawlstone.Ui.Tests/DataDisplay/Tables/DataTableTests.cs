using Crawlstone.Ui.DataDisplay.EmptyStates;
using Crawlstone.Ui.DataDisplay.Tables;
using Crawlstone.Ui.Tests.DataDisplay.Support;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Crawlstone.Ui.Tests.DataDisplay.Tables;

public class DataTableTests : DataDisplayTestBase
{
    [Fact]
    public void Renders_A_Header_Cell_Per_Column_And_A_Row_Per_Item()
    {
        // Act
        var cut = RenderJobs(DataDisplay.Jobs);

        // Assert
        cut.HeaderTitles().Should().Equal(DataDisplay.HostTitle, DataDisplay.PagesTitle);
        cut.FindAll("thead th").Should().AllSatisfy(header => header.GetAttribute("scope").Should().Be("col"));

        cut.Rows().Should().HaveCount(DataDisplay.Jobs.Count);
        cut.CellsOf(cut.Rows()[0]).Should().Equal(DataDisplay.Jobs[0].Host, $"{DataDisplay.Jobs[0].Pages}");
    }

    [Fact]
    public void Names_Its_Focusable_Scrolling_Region_And_Its_Table_By_The_Label()
    {
        // Act
        var cut = RenderJobs(DataDisplay.Jobs);

        // Assert
        cut.Find(".data-table").GetAttribute("role").Should().Be("region");
        cut.Find(".data-table").GetAttribute("aria-label").Should().Be(DataDisplay.TableLabel);
        cut.Find(".data-table").GetAttribute("tabindex").Should().Be("0");

        cut.Find("table").GetAttribute("aria-label").Should().Be(DataDisplay.TableLabel);
    }

    [Fact]
    public void Given_Items_The_Row_Count_And_Each_Row_Index_Count_The_Header_Row()
    {
        // Act
        var cut = RenderJobs(DataDisplay.Jobs);

        // Assert
        cut.Find("table").GetAttribute("aria-rowcount").Should().Be($"{DataDisplay.Jobs.Count + 1}");
        cut.Find("thead tr").GetAttribute("aria-rowindex").Should().Be("1");
        cut.Rows().Select(row => row.GetAttribute("aria-rowindex")).Should().Equal("2", "3", "4");
    }

    // Until the browser has said how many rows fit, which no test of the markup sees
    [Fact]
    public void Given_Rows_To_Come_Skeletons_Stand_In_For_Them_And_None_While_It_Is_Empty()
    {
        // Act
        var cut = RenderJobs(DataDisplay.Jobs);
        var empty = RenderJobs([]);

        // Assert
        cut.FindAll(".data-table-awaited[aria-hidden=true] + .data-table-body").Should().ContainSingle();
        empty.FindAll(".data-table-awaited").Should().BeEmpty();
    }

    [Fact]
    public void Given_Ten_Thousand_Items_It_Renders_A_Window_Of_Them_From_The_First()
    {
        // Arrange
        var jobs = DataDisplay.ManyJobs(10_000);

        // Act
        var cut = RenderJobs(jobs);

        // Assert
        cut.Find("table").GetAttribute("aria-rowcount").Should().Be("10001");
        cut.Rows().Should().NotBeEmpty();
        cut.Rows().Count.Should().BeLessThan(jobs.Count / 10);
        cut.FirstCells()[0].Should().Be(jobs[0].Host);
        cut.Rows()[0].GetAttribute("aria-rowindex").Should().Be("2");
    }

    [Fact]
    public void Given_Loading_It_Shows_Skeleton_Rows_And_Says_It_Is_Busy()
    {
        // Act
        var cut = RenderJobs(DataDisplay.Jobs, loading: true);

        // Assert
        cut.Find("table").GetAttribute("aria-busy").Should().Be("true");
        cut.FindAll("tbody tr[aria-hidden='true'] .skeleton").Should().NotBeEmpty();
        cut.Rows().Should().BeEmpty();
        cut.Find("table").HasAttribute("aria-rowcount").Should().BeFalse();
    }

    [Fact]
    public void Given_Neither_Items_Nor_A_Provider_Yet_It_Loads()
    {
        // Act
        var cut = Render<DataTable<JobRow>>(parameters => parameters
            .Add(table => table.Label, DataDisplay.TableLabel)
            .Add(table => table.Columns, HostColumn()));

        // Assert
        cut.Find("table").GetAttribute("aria-busy").Should().Be("true");
        cut.FindAll(".empty-state").Should().BeEmpty();
    }

    [Fact]
    public void Given_No_Items_It_Shows_The_Default_Empty_State_Across_Every_Column()
    {
        // Act
        var cut = RenderJobs([]);

        // Assert
        cut.Find(".data-table-message").GetAttribute("colspan").Should().Be("2");
        cut.Find(".data-table-message .empty-state-text").TextContent.Should().Be("No results.");
        cut.Find("table").HasAttribute("aria-busy").Should().BeFalse();
    }

    [Fact]
    public void Given_Empty_Content_It_Shows_That_Instead_Of_The_Default()
    {
        // Act
        var cut = Render<DataTable<JobRow>>(parameters => parameters
            .Add(table => table.Label, DataDisplay.TableLabel)
            .Add(table => table.Items, [])
            .Add(table => table.Columns, HostColumn())
            .Add<EmptyState>(table => table.EmptyContent, empty => empty
                .Add(state => state.Text, DataDisplay.EmptyText)));

        // Assert
        cut.Find(".data-table-message .empty-state-text").TextContent.Should().Be(DataDisplay.EmptyText);
    }

    [Fact]
    public void Given_A_Provider_It_Asks_For_The_First_Page_In_The_Current_Sort()
    {
        // Arrange
        var source = new JobSource(DataDisplay.Jobs);
        var sort = new DataTableSort(DataDisplay.HostTitle, DataTableSortDirection.Descending);

        // Act
        RenderProvided(source, sort);

        // Assert
        source.Requests[0].Should().Be(new DataTableRequest(Cursor: null, DataDisplay.PageSize, sort));
    }

    [Fact]
    public void Given_A_Provider_It_Fetches_The_Pages_In_Order_Each_After_The_Cursor_Before()
    {
        // Arrange
        var jobs = DataDisplay.ManyJobs(DataDisplay.PageSize * 3);
        var source = new JobSource(jobs);

        // Act
        var cut = RenderProvided(source, sort: null);

        // Assert
        source.Requests.Select(request => request.Cursor).Should().Equal(
            null,
            $"{DataDisplay.PageSize}",
            $"{DataDisplay.PageSize * 2}"
        );

        cut.FirstCells().Should().Equal(jobs.Select(job => job.Host));
        cut.Find("table").GetAttribute("aria-rowcount").Should().Be($"{jobs.Count + 1}");
    }

    [Fact]
    public async Task Given_A_New_Provider_It_Shows_The_New_Providers_Rows()
    {
        // Arrange
        var first = new JobSource(DataDisplay.Jobs);
        var second = new JobSource(DataDisplay.ReversedJobs);

        var cut = RenderProvided(first, sort: null);

        // Act
        cut.Render(parameters => parameters.Add(table => table.ItemsProvider, second.ProvideAsync));
        await cut.WaitForStateAsync(() => cut.FirstCells().Count == DataDisplay.Jobs.Count, Timeouts.Render);

        // Assert
        cut.FirstCells().Should().Equal(DataDisplay.ReversedJobs.Select(job => job.Host));
    }

    [Fact]
    public async Task Given_A_Provider_Sorted_Anew_It_Shows_The_Rows_In_The_New_Order()
    {
        // Arrange
        var source = new JobSource(DataDisplay.Jobs);
        var cut = RenderProvided(source, sort: null, sortable: true);

        await cut.SortButton(DataDisplay.HostTitle).ClickAsync(new MouseEventArgs());

        // Act
        await cut.SortButton(DataDisplay.HostTitle).ClickAsync(new MouseEventArgs());
        await cut.WaitForStateAsync(() => cut.FirstCells().Count == DataDisplay.Jobs.Count, Timeouts.Render);

        // Assert
        cut.FirstCells().Should().Equal(DataDisplay.ReversedJobs.Select(job => job.Host));
    }

    [Fact]
    public void Given_A_Provider_With_Pages_To_Come_The_Row_Count_Is_Unknown()
    {
        // Arrange
        var source = new JobSource(DataDisplay.ManyJobs(500));

        // Act
        var cut = Render<DataTable<JobRow>>(parameters => parameters
            .Add(table => table.Label, DataDisplay.TableLabel)
            .Add(table => table.ItemsProvider, source.ProvideAsync)
            .Add(table => table.PageSize, 200)
            .Add(table => table.Columns, HostColumn()));

        // Assert
        cut.Find("table").GetAttribute("aria-rowcount").Should().Be("-1");
    }

    [Fact]
    public void Given_A_Pending_First_Page_It_Shows_Skeleton_Rows_And_Says_It_Is_Busy()
    {
        // Arrange
        var source = new JobSource(DataDisplay.Jobs)
        {
            Gate = new TaskCompletionSource()
        };

        // Act
        var cut = RenderProvided(source, sort: null);

        // Assert
        cut.Find("table").GetAttribute("aria-busy").Should().Be("true");
        cut.Settled().Should().BeFalse();
        cut.Rows().Should().BeEmpty();
    }

    [Fact]
    public async Task Given_The_First_Page_Arrives_The_Skeleton_Gives_Way_To_Its_Rows()
    {
        // Arrange
        var source = new JobSource(DataDisplay.Jobs)
        {
            Gate = new TaskCompletionSource()
        };

        var cut = RenderProvided(source, sort: null);

        // Act
        source.Gate.SetResult();
        await cut.WaitForStateAsync(() => cut.Rows().Count == DataDisplay.Jobs.Count, Timeouts.Render);

        // Assert
        cut.Find("table").HasAttribute("aria-busy").Should().BeFalse();
        cut.FirstCells().Should().Equal(DataDisplay.Jobs.Select(job => job.Host));
    }

    [Fact]
    public void Given_Later_Pages_Still_Loading_The_Next_Page_Shows_As_Skeleton_Rows_At_Once()
    {
        // Arrange
        var jobs = DataDisplay.ManyJobs(DataDisplay.PageSize * 3);

        var source = new JobSource(jobs)
        {
            LaterPagesGate = new TaskCompletionSource()
        };

        // Act
        var cut = RenderProvided(source, sort: null);

        // Assert
        cut.Rows().Should().HaveCount(DataDisplay.PageSize);
        cut.SkeletonRows().Should().Be(DataDisplay.PageSize);
        cut.Find("table").GetAttribute("aria-rowcount").Should().Be("-1");
        cut.Find("table").HasAttribute("aria-busy").Should().BeFalse();
    }

    [Fact]
    public async Task Given_The_Later_Pages_Arrive_Their_Skeleton_Rows_Fill_In()
    {
        // Arrange
        var jobs = DataDisplay.ManyJobs(DataDisplay.PageSize * 3);

        var source = new JobSource(jobs)
        {
            LaterPagesGate = new TaskCompletionSource()
        };

        var cut = RenderProvided(source, sort: null);

        // Act
        source.LaterPagesGate.SetResult();
        await cut.WaitForStateAsync(() => cut.Rows().Count == jobs.Count, Timeouts.Render);

        // Assert
        cut.SkeletonRows().Should().Be(0);
        cut.FirstCells().Should().Equal(jobs.Select(job => job.Host));
        cut.Find("table").GetAttribute("aria-rowcount").Should().Be($"{jobs.Count + 1}");
    }

    [Fact]
    public void Given_A_Stated_Total_The_Table_Spans_It_At_Once_With_Skeleton_Rows_For_Pages_To_Come()
    {
        // Arrange
        var jobs = DataDisplay.ManyJobs(DataDisplay.PageSize * 3);

        var source = new JobSource(jobs)
        {
            LaterPagesGate = new TaskCompletionSource(),
            StatesTotal = true
        };

        // Act
        var cut = RenderProvided(source, sort: null);

        // Assert
        cut.Find("table").GetAttribute("aria-rowcount").Should().Be($"{jobs.Count + 1}");
        cut.Rows().Should().HaveCount(DataDisplay.PageSize);
        cut.SkeletonRows().Should().Be(jobs.Count - DataDisplay.PageSize);
    }

    [Fact]
    public void Given_A_Provider_Without_Rows_It_Shows_The_Empty_State()
    {
        // Arrange
        var source = new JobSource([]);

        // Act
        var cut = RenderProvided(source, sort: null);

        // Assert
        cut.Find(".data-table-message .empty-state-text").TextContent.Should().Be("No results.");
    }

    [Fact]
    public void Given_A_Failing_Provider_It_Says_What_Happened_And_Offers_To_Try_Again()
    {
        // Arrange
        var source = new JobSource(DataDisplay.Jobs)
        {
            Fails = true
        };

        // Act
        var cut = RenderProvided(source, sort: null);

        // Assert
        cut.Find(".data-table-message .empty-state-text").TextContent.Should().Be("The rows couldn't be loaded.");
        cut.Find(".data-table-message button").TextContent.Trim().Should().Be("Try again");
        cut.Find("table").HasAttribute("aria-busy").Should().BeFalse();
    }

    [Fact]
    public void Given_Error_Content_It_Shows_That_Instead_Of_The_Default()
    {
        // Arrange
        var source = new JobSource(DataDisplay.Jobs)
        {
            Fails = true
        };

        // Act
        var cut = Render<DataTable<JobRow>>(parameters => parameters
            .Add(table => table.Label, DataDisplay.TableLabel)
            .Add(table => table.ItemsProvider, source.ProvideAsync)
            .Add(table => table.Columns, HostColumn())
            .Add<EmptyState>(table => table.ErrorContent, error => error
                .Add(state => state.Text, DataDisplay.EmptyText)));

        // Assert
        cut.Find(".data-table-message .empty-state-text").TextContent.Should().Be(DataDisplay.EmptyText);
    }

    [Fact]
    public async Task Given_A_Retry_After_A_Failure_It_Loads_The_Rows_From_The_First_Page()
    {
        // Arrange
        var source = new JobSource(DataDisplay.Jobs)
        {
            Fails = true
        };

        var cut = RenderProvided(source, sort: null);
        source.Fails = false;

        // Act
        await cut.Find(".data-table-message button").ClickAsync(new MouseEventArgs());

        // Assert
        source.Requests.Should().HaveCount(2);
        source.Requests[1].Cursor.Should().BeNull();
        cut.FirstCells().Should().Equal(DataDisplay.Jobs.Select(job => job.Host));
    }

    [Fact]
    public void Given_A_Sortable_Column_Its_Title_Is_A_Button_And_No_Column_Claims_A_Sort()
    {
        // Act
        var cut = RenderSortable(DataDisplay.Jobs, sort: null);

        // Assert
        cut.SortButton(DataDisplay.HostTitle).TextContent.Trim().Should().Be(DataDisplay.HostTitle);
        cut.SortIcon(DataDisplay.HostTitle).Should().Be("chevrons-up-down");

        cut.FindAll("th[aria-sort]").Should().BeEmpty();
        cut.Header(DataDisplay.PagesTitle).QuerySelector("button").Should().BeNull();
    }

    [Theory]
    [InlineData(DataTableSortDirection.Ascending, "ascending", "arrow-up")]
    [InlineData(DataTableSortDirection.Descending, "descending", "arrow-down")]
    public void Given_A_Sort_The_Sorted_Column_Says_Its_Direction(
        DataTableSortDirection direction, string ariaSort, string icon)
    {
        // Arrange
        var sort = new DataTableSort(DataDisplay.HostTitle, direction);

        // Act
        var cut = RenderSortable(DataDisplay.Jobs, sort);

        // Assert
        cut.Header(DataDisplay.HostTitle).GetAttribute("aria-sort").Should().Be(ariaSort);
        cut.SortIcon(DataDisplay.HostTitle).Should().Be(icon);
    }

    [Fact]
    public async Task Given_A_Click_On_A_Sortable_Title_It_Sorts_By_That_Column_Ascending()
    {
        // Arrange
        var sorts = new List<DataTableSort?>();
        var cut = RenderSortable(DataDisplay.Jobs, sort: null, sorts.Add);

        // Act
        await cut.SortButton(DataDisplay.HostTitle).ClickAsync(new MouseEventArgs());

        // Assert
        sorts.Should().Equal(new DataTableSort(DataDisplay.HostTitle, DataTableSortDirection.Ascending));
        cut.Header(DataDisplay.HostTitle).GetAttribute("aria-sort").Should().Be("ascending");
    }

    [Fact]
    public async Task Given_A_Second_Click_On_The_Same_Title_It_Sorts_Descending()
    {
        // Arrange
        var sorts = new List<DataTableSort?>();
        var cut = RenderSortable(DataDisplay.Jobs, sort: null, sorts.Add);

        await cut.SortButton(DataDisplay.HostTitle).ClickAsync(new MouseEventArgs());

        // Act
        await cut.SortButton(DataDisplay.HostTitle).ClickAsync(new MouseEventArgs());

        // Assert
        sorts[^1].Should().Be(new DataTableSort(DataDisplay.HostTitle, DataTableSortDirection.Descending));
        cut.Header(DataDisplay.HostTitle).GetAttribute("aria-sort").Should().Be("descending");
    }

    [Fact]
    public async Task Given_A_New_Sort_With_A_Provider_It_Loads_Once_From_The_First_Page_In_That_Order()
    {
        // Arrange
        var source = new JobSource(DataDisplay.Jobs);
        var cut = RenderProvided(source, sort: null, sortable: true);

        // Act
        await cut.SortButton(DataDisplay.HostTitle).ClickAsync(new MouseEventArgs());

        // Assert
        source.Requests.Should().HaveCount(2);
        source.Requests[1].Should().Be(new DataTableRequest(Cursor: null, DataDisplay.PageSize, cut.Instance.Sort));
        cut.Instance.Sort.Should().Be(new DataTableSort(DataDisplay.HostTitle, DataTableSortDirection.Ascending));
    }

    [Fact]
    public void Given_A_Sort_Set_By_The_Page_With_A_Provider_It_Loads_In_That_Order()
    {
        // Arrange
        var source = new JobSource(DataDisplay.Jobs);
        var sort = new DataTableSort(DataDisplay.PagesTitle, DataTableSortDirection.Descending);
        var cut = RenderProvided(source, sort: null);

        // Act
        cut.Render(parameters => parameters.Add(table => table.Sort, sort));

        // Assert
        source.Requests.Should().HaveCount(2);
        source.Requests[1].Sort.Should().Be(sort);
    }

    [Theory]
    [InlineData(DataTableDensity.Default, "default")]
    [InlineData(DataTableDensity.Compact, "compact")]
    public void Given_A_Density_It_Sets_The_Density_Attribute(DataTableDensity density, string expected)
    {
        // Act
        var cut = Render<DataTable<JobRow>>(parameters => parameters
            .Add(table => table.Label, DataDisplay.TableLabel)
            .Add(table => table.Items, DataDisplay.Jobs)
            .Add(table => table.Density, density)
            .Add(table => table.Columns, HostColumn()));

        // Assert
        cut.Find(".data-table").GetAttribute("data-density").Should().Be(expected);
    }

    [Fact]
    public void Given_A_Class_And_Attributes_They_Land_On_The_Scrolling_Region()
    {
        // Act
        var cut = Render<DataTable<JobRow>>(parameters => parameters
            .Add(table => table.Label, DataDisplay.TableLabel)
            .Add(table => table.Items, DataDisplay.Jobs)
            .Add(table => table.Class, "jobs-table")
            .AddUnmatched("data-testid", "jobs")
            .Add(table => table.Columns, HostColumn()));

        // Assert
        cut.Find("[role=region]").ClassList.Should().Equal("data-table", "jobs-table");
        cut.Find("[role=region]").GetAttribute("data-testid").Should().Be("jobs");
    }

    [Fact]
    public void Given_A_Column_With_Neither_A_Value_Nor_A_Template_The_Render_Fails_Naming_Both()
    {
        // Act
        var render = () => Render<DataTable<JobRow>>(parameters => parameters
            .Add(table => table.Label, DataDisplay.TableLabel)
            .Add(table => table.Items, DataDisplay.Jobs)
            .Add<DataTableColumn<JobRow>>(table => table.Columns, column => column
                .Add(empty => empty.Title, DataDisplay.PagesTitle)));

        // Assert
        render.Should().Throw<InvalidOperationException>().WithMessage("*needs a Value or a Template*");
    }

    [Fact]
    public void Given_A_Column_Shown_Later_Before_Another_It_Takes_Its_Place()
    {
        // Arrange
        var hosts = ColumnOf(DataDisplay.HostTitle, job => job.Host);
        var pages = ColumnOf(DataDisplay.PagesTitle, job => job.Pages);
        var without = AtPlaces(null, pages);
        var with = AtPlaces(hosts, pages);

        var cut = Render<DataTable<JobRow>>(parameters => parameters
            .Add(table => table.Label, DataDisplay.TableLabel)
            .Add(table => table.Items, DataDisplay.Jobs)
            .Add(table => table.Columns, without));

        // Act
        cut.Render(parameters => parameters.Add(table => table.Columns, with));

        // Assert
        cut
            .FindAll("thead th")
            .Select(head => head.TextContent.Trim())
            .Should()
            .Equal(DataDisplay.HostTitle, DataDisplay.PagesTitle);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Given_A_Row_Sorted_In_Above_Every_Cell_Stays_With_Its_Item(bool byKey)
    {
        // Arrange
        var jobs = DataDisplay.Jobs;
        var cut = RenderProbed([jobs[1], jobs[2]], byKey);

        // Act
        cut.Render(table => table.Add(rows => rows.Items, [jobs[0], jobs[1], jobs[2]]));

        // Assert
        cut.FindComponents<CellProbe>().Should().HaveCount(3);
        cut.FindComponents<CellProbe>().Should().OnlyContain(probe => probe.Instance.KeptItsItem);
    }

    [Fact]
    public void Given_A_Key_A_Changed_Item_Keeps_Its_Cells()
    {
        // Arrange
        var jobs = DataDisplay.Jobs;
        var cut = RenderProbed([jobs[0], jobs[1]], byKey: true);
        var cells = cut.FindComponents<CellProbe>().Select(probe => probe.Instance).ToList();

        // Act
        cut.Render(table => table.Add(rows => rows.Items, [jobs[0] with { Pages = 7 }, jobs[1]]));

        // Assert
        cut.FindComponents<CellProbe>().Select(probe => probe.Instance).Should().Equal(cells);
    }

    [Fact]
    public void Given_Equal_Items_Each_Has_A_Row()
    {
        // Act
        var cut = RenderJobs([DataDisplay.Jobs[0], DataDisplay.Jobs[0]]);

        // Assert
        cut.Rows().Should().HaveCount(2);
    }

    [Fact]
    public void Its_Box_Is_Watched_So_Focus_Outlasts_A_Row_That_Leaves()
    {
        // Arrange
        var script = JSInterop.SetupModule("./_content/Crawlstone.Ui/js/data-table.js");
        script.SetupVoid("watch", _ => true).SetVoidResult();

        // Act
        var cut = RenderJobs(DataDisplay.Jobs);

        // Assert
        cut.WaitForAssertion(() => script.VerifyInvoke("watch"), Timeouts.Render);
    }

    private IRenderedComponent<DataTable<JobRow>> RenderProbed(IReadOnlyList<JobRow> jobs, bool byKey) =>
        Render<DataTable<JobRow>>(parameters => parameters
            .Add(table => table.Label, DataDisplay.TableLabel)
            .Add(table => table.Items, jobs)
            .Add(table => table.ItemKey, byKey ? job => job.Number : null)
            .Add<DataTableColumn<JobRow>>(table => table.Columns, column => column
                .Add(host => host.Title, DataDisplay.HostTitle)
                .Add(host => host.Template, job => builder =>
                {
                    builder.OpenComponent<CellProbe>(0);
                    builder.AddComponentParameter(1, nameof(CellProbe.Host), job.Host);
                    builder.CloseComponent();
                })));

    private IRenderedComponent<DataTable<JobRow>> RenderJobs(
        IReadOnlyList<JobRow> jobs, bool loading = false) =>
        Render<DataTable<JobRow>>(parameters => parameters
            .Add(table => table.Label, DataDisplay.TableLabel)
            .Add(table => table.Items, jobs)
            .Add(table => table.Loading, loading)
            .Add(table => table.Columns, HostColumn())
            .Add(table => table.Columns, PagesColumn()));

    private IRenderedComponent<DataTable<JobRow>> RenderProvided(
        JobSource source, DataTableSort? sort, bool sortable = false) =>
        Render<DataTable<JobRow>>(parameters => parameters
            .Add(table => table.Label, DataDisplay.TableLabel)
            .Add(table => table.ItemsProvider, source.ProvideAsync)
            .Add(table => table.PageSize, DataDisplay.PageSize)
            .Add(table => table.Sort, sort)
            .Add<DataTableColumn<JobRow>>(table => table.Columns, column => column
                .Add(host => host.Title, DataDisplay.HostTitle)
                .Add(host => host.Value, job => job.Host)
                .Add(host => host.Sortable, sortable)));

    private IRenderedComponent<DataTable<JobRow>> RenderSortable(
        IReadOnlyList<JobRow> jobs, DataTableSort? sort, Action<DataTableSort?>? sorted = null) =>
        Render<DataTable<JobRow>>(parameters => parameters
            .Add(table => table.Label, DataDisplay.TableLabel)
            .Add(table => table.Items, jobs)
            .Add(table => table.Sort, sort)
            .Add(table => table.SortChanged, sorted ?? (_ => { }))
            .Add<DataTableColumn<JobRow>>(table => table.Columns, column => column
                .Add(host => host.Title, DataDisplay.HostTitle)
                .Add(host => host.Value, job => job.Host)
                .Add(host => host.Sortable, true))
            .Add(table => table.Columns, PagesColumn()));

    // A column as markup writes it, so a test can place it with AtPlaces
    private static RenderFragment ColumnOf(string title, Func<JobRow, object?> value) =>
        builder =>
        {
            builder.OpenComponent<DataTableColumn<JobRow>>(0);
            builder.AddComponentParameter(1, nameof(DataTableColumn<>.Title), title);
            builder.AddComponentParameter(2, nameof(DataTableColumn<>.Value), value);
            builder.CloseComponent();
        };
}
