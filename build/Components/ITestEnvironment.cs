using Fallout.Common;
using Fallout.Common.Tooling;
using Fallout.Common.Tools.DotNet;
using Serilog;
using Tools;

namespace Components;

interface ITestEnvironment : IFalloutBuild
{
    Configure<DotNetTestSettings> TestEnvironment => _ => _
        .SetProcessEnvironmentVariable("CHROME_PATH", TestBrowser.Executable);

    Target SetUpTestEnvironment => _ => _
        .Description("Downloads the ungoogled-chromium the tests run in")
        .OnlyWhenStatic(() => !TestBrowser.IsInstalled)
        .Executes(async () =>
        {
            await TestBrowser.InstallAsync(TemporaryDirectory);
            Log.Information("Run single tests with CHROME_PATH={Browser}", TestBrowser.Executable);
        });
}
