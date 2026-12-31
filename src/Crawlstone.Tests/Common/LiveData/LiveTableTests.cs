using System.Reflection;
using Crawlstone.Dashboard.LiveData;
using Crawlstone.Engine.Infrastructure.LiveData;
using Crawlstone.Tests.Common.LiveData.Support;
using Crawlstone.Tests.Testing.Design.DataDisplay;
using Crawlstone.Ui.DataDisplay.Tables;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web.Virtualization;

namespace Crawlstone.Tests.Common.LiveData;

// A table that LiveRows with a RowRefresh bring up to date
public sealed class LiveTableTests : DataDisplayTestBase
{
    private const int PageSize = 200;

    private readonly WarningRecorder<LiveFeed> _logger = new();

    private readonly RefreshClock _clock = new();

    private LiveFeed Feed => field ??= new LiveFeed(_logger);

    private LiveRows<LiveJob>? _rows;

    private IRenderedComponent<DataTable<LiveJob>> _cut = null!;

    private int _made;

    // Set once the rows asked their page to render again
    private readonly TaskCompletionSource _asked = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private LiveRows<LiveJob> Rows => _rows!;

    [Fact]
    public async Task Given_An_Update_The_Rows_On_Screen_Change_Where_They_Stand()
    {
        // Arrange
        var source = new LiveJobSource(LiveJobSource.RunningJobs(3));
        Show(source);
        var made = _made;
        source.Finish(1);

        // Act
        await PublishAsync();

        // Assert
        await ShowsAsync("running", "done", "running");
        _made.Should().Be(made);
        _cut.FindAll(".data-table-body tr.data-table-row[aria-hidden]").Count.Should().Be(0);
        source.Requests.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_More_Rows_Than_The_Screen_Holds_Only_Those_Shown_Are_Read()
    {
        // Arrange
        var jobs = LiveJobSource.RunningJobs(PageSize);
        var source = new LiveJobSource(jobs);
        Show(source);
        var shown = States().Count;

        // Act
        await PublishAsync();
        await ReadAsync(source);

        // Assert
        shown.Should().BeLessThan(PageSize);
        source.Reads.Should().ContainSingle();
        source.Reads[0].Should().Equal(jobs.Take(shown).Select(job => job.Id));
    }

    [Fact]
    public async Task Given_Rows_That_Come_Into_View_After_An_Update_They_Are_Read_Without_A_Skeleton()
    {
        // Arrange
        var source = new LiveJobSource(LiveJobSource.RunningJobs(PageSize));
        Show(source);
        await PublishAsync();
        await ReadAsync(source);
        await _clock.WaitingAsync(Timeouts.Render, Ct);
        source.Finish(PageSize - 1);

        // Act
        await ScrollToEndAsync();
        (await _clock.WaitingAsync(Timeouts.Render, Ct)).Should().BeTrue();
        await AdvanceAsync();

        // Assert
        _cut
            .FindAll(".data-table-body tr.data-table-row")
            .Last()
            .GetAttribute("aria-rowindex")
            .Should().Be($"{PageSize + 1}");
        await _cut.WaitForAssertionAsync(() => States()[^1].Should().Be("done"), Timeouts.Render);
        source.Reads.Should().HaveCount(2);
        _cut.FindAll(".data-table-body tr.data-table-row[aria-hidden]").Count.Should().Be(0);
    }

    [Fact]
    public async Task Given_No_Update_Since_They_Loaded_Rows_That_Come_Into_View_Are_Not_Read()
    {
        // Arrange
        var source = new LiveJobSource(LiveJobSource.RunningJobs(PageSize));
        Show(source);

        // Act
        await ScrollToEndAsync();
        await AdvanceAsync();

        // Assert
        source.Reads.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Row_That_Left_The_Filter_It_Stays_And_Shows_Its_New_State()
    {
        // Arrange
        var source = new LiveJobSource(LiveJobSource.RunningJobs(3))
        {
            Listed = LiveJobSource.Running,
            Newer = 2
        };

        Show(source);
        source.Finish(0);

        // Act
        await PublishAsync();

        // Assert
        await ShowsAsync("done", "running", "running");
        Rows.NewCount.Should().Be(2);
    }

    [Fact]
    public async Task Given_An_Empty_Table_The_First_New_Row_Fills_It()
    {
        // Arrange
        var source = new LiveJobSource(LiveJobSource.RunningJobs(1))
        {
            Listed = LiveJobSource.Done,
            Newer = 1
        };

        Show(source);
        source.Finish(0);

        // Act
        await PublishAsync();
        await _asked.Task.WaitAsync(Timeouts.Render, TimeProvider.System, Ct);
        _cut.Render(parameters => parameters.Add(table => table.ItemsProvider, Rows.Provider));

        // Assert
        await ShowsAsync("done");
        source.Reads.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Row_That_Is_Gone_It_Stays_As_It_Was()
    {
        // Arrange
        var source = new LiveJobSource(LiveJobSource.RunningJobs(3));
        Show(source);
        source.Delete(0);
        source.Finish(0);

        // Act
        await PublishAsync();

        // Assert
        await ShowsAsync("running", "done", "running");
    }

    [Fact]
    public async Task Given_A_Read_That_Fails_The_Rows_Stay_And_The_Failure_Is_Logged()
    {
        // Arrange
        var source = new LiveJobSource(LiveJobSource.RunningJobs(3))
        {
            ReadFails = true
        };

        Show(source);
        source.Finish(0);

        // Act
        await PublishAsync();

        // Assert
        await _logger.Warned.WaitAsync(Timeouts.Render, TimeProvider.System, Ct);
        await ShowsAsync("running", "running", "running");
        _logger.All.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_The_Last_Read_Fails_The_Rows_Are_Read_Again_Without_An_Update()
    {
        // Arrange
        var source = new LiveJobSource(LiveJobSource.RunningJobs(3))
        {
            ReadFails = true
        };

        Show(source);
        source.Finish(0);
        await PublishAsync();
        source.ReadFails = false;

        // Act
        await _cut.InvokeAsync(() => _clock.Advance(TimeSpan.FromSeconds(1)));
        await AdvanceAsync();

        // Assert
        await ShowsAsync("done", "running", "running");
    }

    [Fact]
    public async Task Given_An_Update_While_The_First_Page_Loads_Its_Rows_Are_Read_Again()
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var source = new LiveJobSource(LiveJobSource.RunningJobs(3))
        {
            PageGate = gate
        };

        Show(source);
        source.Finish(0);
        await PublishAsync();

        // Act
        await _cut.InvokeAsync(gate.SetResult);
        await AdvanceAsync();

        // Assert
        await ShowsAsync("done", "running", "running");
    }

    [Fact]
    public async Task Given_An_Update_During_A_Read_The_Rows_Get_Another()
    {
        // Arrange
        var source = new LiveJobSource(LiveJobSource.RunningJobs(3))
        {
            ReadGate = new TaskCompletionSource()
        };

        Show(source);
        await PublishAsync();
        await ReadAsync(source);
        source.Finish(2);
        await PublishAsync();
        var gate = source.ReadGate;
        source.ReadGate = null;

        // Act
        await _clock.WaitingAsync(Timeouts.Render, Ct);
        await _cut.InvokeAsync(gate.SetResult);
        (await _clock.WaitingAsync(Timeouts.Render, Ct)).Should().BeTrue();
        await AdvanceAsync();

        // Assert
        await ShowsAsync("running", "running", "done");
        source.Reads.Should().HaveCount(2);
    }

    [Theory]
    [InlineData("show-new")]
    [InlineData("retry")]
    public async Task Given_A_Read_That_Returns_After_The_Rows_Loaded_Again_It_Changes_Nothing(string reload)
    {
        // Arrange
        var source = new LiveJobSource(LiveJobSource.RunningJobs(3));
        Show(source);
        source.Move(0, "outdated");
        var gate = source.ReadGate = new TaskCompletionSource();
        await PublishAsync();
        source.Finish(0);

        // Act
        await _cut.InvokeAsync(() => ReloadAsync(reload));
        await _cut.InvokeAsync(gate.SetResult);

        // Assert
        await ShowsAsync("done", "running", "running");
        _logger.All.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Read_That_Returns_After_A_New_Filter_It_Changes_Nothing()
    {
        // Arrange
        var source = new LiveJobSource(LiveJobSource.RunningJobs(3));
        Show(source);
        source.Move(0, "outdated");
        var gate = source.ReadGate = new TaskCompletionSource();
        await PublishAsync();
        var other = new LiveJobSource(LiveJobSource.RunningJobs(2));

        // Act
        await _cut.InvokeAsync(() =>
        {
            Rows.Show(other.ProvideAsync, (_, _, _) => Task.FromResult(0));
            _cut.Render(parameters => parameters.Add(table => table.ItemsProvider, Rows.Provider));
        });
        await _cut.InvokeAsync(gate.SetResult);

        // Assert
        await ShowsAsync("running", "running");
        _logger.All.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_A_Page_That_Closed_A_Read_That_Returns_Changes_Nothing()
    {
        // Arrange
        var source = new LiveJobSource(LiveJobSource.RunningJobs(3));
        Show(source);
        source.Finish(0);
        var gate = source.ReadGate = new TaskCompletionSource();
        await PublishAsync();
        await ReadAsync(source);

        // Act
        Rows.Dispose();
        await _cut.InvokeAsync(gate.SetResult);
        await PublishAsync();

        // Assert
        await ShowsAsync("running", "running", "running");
        source.Reads.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_A_Read_Under_Way_Closing_The_Page_Cancels_It()
    {
        // Arrange
        var source = new LiveJobSource(LiveJobSource.RunningJobs(3))
        {
            ReadGate = new TaskCompletionSource()
        };

        Show(source);
        await PublishAsync();
        await ReadAsync(source);

        // Act
        Rows.Dispose();

        // Assert
        source.ReadTokens.Should().ContainSingle();
        source.ReadTokens[0].IsCancellationRequested.Should().BeTrue();
        await _cut.InvokeAsync(source.ReadGate.SetResult);
    }

    [Fact]
    public async Task Given_A_Scroll_During_A_Read_The_Rows_Now_Shown_Are_Read_Too()
    {
        // Arrange
        var source = new LiveJobSource(LiveJobSource.RunningJobs(PageSize));
        Show(source);
        source.Finish(PageSize - 1);
        var gate = source.ReadGate = new TaskCompletionSource();
        await PublishAsync();
        await ReadAsync(source);
        source.ReadGate = null;
        await ScrollToEndAsync();
        await _clock.WaitingAsync(Timeouts.Render, Ct);

        // Act
        await _cut.InvokeAsync(gate.SetResult);
        (await _clock.WaitingAsync(Timeouts.Render, Ct)).Should().BeTrue();
        await AdvanceAsync();

        // Assert
        await _cut.WaitForAssertionAsync(() => States()[^1].Should().Be("done"), Timeouts.Render);
        source.Reads.Should().HaveCount(2);
        _logger.All.Should().BeEmpty();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public async Task Given_Rows_Joining_A_Source_That_Grows_They_Show_After_The_Loaded_Ones(int loaded)
    {
        // Arrange
        var source = new LiveJobSource(LiveJobSource.RunningJobs(loaded));
        Show(source, grows: true);
        var made = _made;
        source.Append(2);

        // Act
        await PublishAsync();
        await ScrollToEndAsync();

        // Assert
        _cut.WaitForAssertion(() => States().Should().HaveCount(loaded + 2), Timeouts.Render);
        Rows.NewCount.Should().Be(0);
        _made.Should().Be(made + 2);
        source.Requests.Select(request => request.Cursor).Should().Equal(
            null, $"site-{loaded - 1:D5}.example");
    }

    private Task ReloadAsync(string reload)
    {
        if (reload == "retry") return _cut.Instance.RefreshDataAsync();

        Rows.ShowNew();
        _cut.Render(parameters => parameters.Add(table => table.ItemsProvider, Rows.Provider));
        return Task.CompletedTask;
    }

    private void Show(LiveJobSource source, bool grows = false)
    {
        _rows = new LiveRows<LiveJob>(
            Feed, _clock, LiveTopics.Jobs, work => _cut.InvokeAsync(work), () => _asked.TrySetResult(), source.Refresh);
        if (grows) _rows.ShowGrowing(source.ProvideAsync, source.CountAsync);
        else _rows.Show(source.ProvideAsync, (_, _, _) => Task.FromResult(source.Newer));

        _cut = Render<DataTable<LiveJob>>(parameters => parameters
            .Add(table => table.Label, DataDisplay.TableLabel)
            .Add(table => table.ItemsProvider, _rows.Provider)
            .Add(table => table.Live, _rows)
            .Add(table => table.PageSize, PageSize)
            .Add<DataTableColumn<LiveJob>>(table => table.Columns, column => column
                .Add(state => state.Title, "State")
                .Add(state => state.Template, ProbeOf)));
    }

    private RenderFragment ProbeOf(LiveJob job) =>
        builder =>
        {
            builder.OpenComponent<RowProbe>(0);
            builder.AddComponentParameter(1, nameof(RowProbe.Text), job.State);
            builder.AddComponentParameter(2, nameof(RowProbe.Made), () => { _made++; });
            builder.CloseComponent();
        };

    private static Task ReadAsync(LiveJobSource source) =>
        source.FirstRead.WaitAsync(Timeouts.Render, TimeProvider.System, Ct);

    // Waits for the rows: a refresh goes on in steps, which queue on the dispatcher of the page while that is busy
    private Task ShowsAsync(params string[] states) =>
        _cut.WaitForAssertionAsync(() => States().Should().Equal(states), Timeouts.Render);

    private IReadOnlyList<string> States() =>
    [
        .. _cut
            .FindAll(".data-table-body tr.data-table-row button")
            .Select(button => button.TextContent)
    ];

    private async Task PublishAsync()
    {
        Feed.Publish(new LiveUpdate(LiveTopics.Jobs));
        await AdvanceAsync();
    }

    // An idle dispatcher runs what the timer started at once, unless a test holds it back with a gate
    private Task AdvanceAsync()
    {
        _clock.Advance(RefreshClock.Interval);
        return _cut.InvokeAsync(() => { });
    }

    // Tells Virtualize, as its script would, that the reader scrolled to the end
    private Task ScrollToEndAsync()
    {
        var virtualize = _cut.Instance
            .GetType()
            .GetField("_virtualize", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(_cut.Instance)!;
        var callbacks = virtualize
            .GetType()
            .Assembly
            .GetType("Microsoft.AspNetCore.Components.Web.Virtualization.IVirtualizeJsCallbacks")!;
        var scrolled = callbacks.GetMethod("OnAfterSpacerVisible")!;
        var reason = Activator.CreateInstance(scrolled.GetParameters()[3].ParameterType);
        var shown = States().Count;

        return _cut.InvokeAsync(() => scrolled.Invoke(virtualize, [0f, shown * 40f, 400f, reason]));
    }

    protected override void Dispose(bool disposing)
    {
        _rows?.Dispose();
        base.Dispose(disposing);
    }
}
