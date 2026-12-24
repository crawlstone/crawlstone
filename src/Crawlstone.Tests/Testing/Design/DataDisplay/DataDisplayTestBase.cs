using Crawlstone.Ui.DataDisplay.Code;
using Crawlstone.Ui.DataDisplay.Tables;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Crawlstone.Tests.Testing.Design.DataDisplay;

public abstract class DataDisplayTestBase : ComponentTestBase
{
    protected DataDisplayTestData DataDisplay => Data.DataDisplay;

    // The clock every component of the group reads, standing at the test's own instant until a test advances it
    protected FakeTimeProvider Time => field ??= new FakeTimeProvider(DataDisplay.Now);

    protected override void InitializeComponentServices()
    {
        Time.SetLocalTimeZone(DataDisplay.LocalZone);
        Services.AddSingleton<TimeProvider>(Time);
    }

    protected Action<ComponentParameterCollectionBuilder<DataTableColumn<JobRow>>> HostColumn() =>
        column => column
            .Add(host => host.Title, DataDisplay.HostTitle)
            .Add(host => host.Value, job => job.Host);

    protected Action<ComponentParameterCollectionBuilder<DataTableColumn<JobRow>>> PagesColumn() =>
        column => column
            .Add(pages => pages.Title, DataDisplay.PagesTitle)
            .Add(pages => pages.Value, job => job.Pages)
            .Add(pages => pages.Align, DataTableAlign.End);

    // Set up on first use, so a test can plan its clipboard calls in Arrange, before the services hook runs
    protected BunitJSModuleInterop Clipboard => field ??= JSInterop.SetupModule(ClipboardModule.ModulePath);
}
