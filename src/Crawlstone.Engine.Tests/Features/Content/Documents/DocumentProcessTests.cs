using System.Diagnostics;
using System.Text.RegularExpressions;
using Crawlstone.Engine.Features.Content;
using Crawlstone.Engine.Features.Content.Documents;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Features.Content.Documents.Support;
using Crawlstone.Engine.Tests.Features.Settings.Support;

namespace Crawlstone.Engine.Tests.Features.Content.Documents;

public class DocumentProcessTests : UnitTestBase
{
    // Everything a process may be given; no setting and no secret of the app is among it
    private static readonly string[] Handed =
    [
        "PATH", "HOME", "TMPDIR", "LANG", "LD_LIBRARY_PATH", "DOTNET_ROOT", "DOTNET_SYSTEM_GLOBALIZATION_INVARIANT",
        "DOTNET_STARTUP_HOOKS", "DOTNET_gcServer", "DOTNET_gcConcurrent", "DOTNET_EnableDiagnostics",
        "DOTNET_GCHeapHardLimit"
    ];

    private readonly LogRecorder _log = new();

    [Fact]
    public async Task Given_A_Cancelled_Read_Its_Process_Is_Gone()
    {
        // Arrange
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var documents = new DocumentProcess(DocumentRuntime.Current, _log);

        // Act
        var endless = documents.ReadAsync(HostileDocuments.DrawingsWithinDrawings(), DocumentKind.Pdf, 1, stop.Token);
        using var process = Process.GetProcessById(StartedProcess());
        var wasRunning = !process.HasExited;

        await stop.CancelAsync();
        var thrown = await Record.ExceptionAsync(() => endless.WaitAsync(Timeouts.Fetch, TimeProvider.System, Ct));

        // Assert
        thrown.Should().BeAssignableTo<OperationCanceledException>();
        process.HasExited.Should().BeTrue();
        wasRunning.Should().BeTrue();
    }

    [Fact]
    public async Task Given_A_Secret_In_The_Environment_Its_Process_Gets_Only_What_It_Needs()
    {
        // Arrange
        using var script = new ReaderScript("tr '\\0' '\\n' < /proc/$$/environ > \"$0.out\"; exit 1");
        Environment.SetEnvironmentVariable("CRAWLSTONE_FAKE_SECRET", "fake-secret");

        // Act
        await ErrorOfAsync(script.Runtime);
        var names = script.Output.Select(line => line.Split('=')[0]);

        // Assert
        names.Should().Contain("PATH");
        names.Should().BeSubsetOf(Handed);
    }

    [Theory]
    [InlineData(134, "Stack overflow.", ErrorCode.Unprocessable)]
    [InlineData(134, "Fatal error. System.AccessViolationException", ErrorCode.Unprocessable)]
    [InlineData(134, "Out of memory.", ErrorCode.TooLarge)]
    [InlineData(134, "Unhandled exception. System.OutOfMemoryException", ErrorCode.TooLarge)]
    [InlineData(134, "Unhandled exception. System.ArgumentException", ErrorCode.Internal)]
    [InlineData(134, "Process terminated. No ICU package", ErrorCode.Internal)]
    [InlineData(137, "", ErrorCode.Internal)]
    [InlineData(137, "Stack overflow.", ErrorCode.Internal)]
    [InlineData(139, "", ErrorCode.Internal)]
    [InlineData(150, "You must install or update .NET", ErrorCode.Internal)]
    public async Task Given_A_Process_Without_An_Answer_Only_What_A_Document_Can_Do_Is_Blamed_On_It(
        int exitCode, string complaint, ErrorCode code)
    {
        // Arrange
        using var script = new ReaderScript($"echo '{complaint}' >&2; exit {exitCode}");

        // Act
        var error = await ErrorOfAsync(script.Runtime);

        // Assert
        error.Code.Should().Be(code);
        _log.Lines.Should().ContainSingle(line => line.Contains($"code {exitCode}") && line.Contains(complaint));
    }

    [Fact]
    public async Task Given_A_Long_Complaint_Its_Head_Is_Logged_On_One_Line()
    {
        // Arrange
        using var script = new ReaderScript("yes 'pump' | head -c 5000000 >&2; exit 1");

        // Act
        await ErrorOfAsync(script.Runtime);

        // Assert
        _log.Lines.Should().ContainSingle(line => line.Contains("pump pump"));
        _log.Lines.Should().OnlyContain(line => line.Length < 2_200 && !line.Contains('\n'));
    }

    [Fact]
    public async Task Given_No_Runtime_The_Document_Is_Not_Blamed()
    {
        // Act
        var error = await ErrorOfAsync(new DocumentRuntime("/nowhere/dotnet", "/nowhere/Crawlstone.dll"));

        // Assert
        error.Code.Should().Be(ErrorCode.Internal);
        _log.Text.Should().Contain("could not be started");
    }

    [Fact]
    public async Task Given_A_Read_Is_Over_Its_Three_Streams_Are_Closed()
    {
        // Arrange
        using var script = new ReaderScript("links=$(readlink /proc/$$/fd/[012]); echo \"$links\" > \"$0.out\"; exit 1");

        // Act
        await ErrorOfAsync(script.Runtime);
        var open = Directory
            .GetFiles("/proc/self/fd")
            .Select(descriptor => new FileInfo(descriptor).LinkTarget);

        // Assert
        script.Output.Should().HaveCount(3);
        script.Output.Should().OnlyContain(pipe => pipe.StartsWith("pipe:["));
        open.Should().NotContain(link => script.Output.Contains(link));
    }

    private int StartedProcess() => int.Parse(Regex.Match(_log.Text, @"Process (\d+) reads").Groups[1].Value);

    private async Task<CrawlstoneError> ErrorOfAsync(DocumentRuntime runtime)
    {
        var documents = new DocumentProcess(runtime, _log);
        var thrown = await Record.ExceptionAsync(() => documents.ReadAsync([1], DocumentKind.Pdf, 1, Ct));

        return ((CrawlstoneException)thrown!).Error;
    }
}
