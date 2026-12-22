using Flint.Features.Content;
using Flint.Features.Content.Documents;
using Flint.Infrastructure.Errors;
using Flint.Tests.Features.Content.Documents.Support;
using Flint.Tests.Features.Settings.Support;

namespace Flint.Tests.Features.Content.Documents;

public class DocumentProcessTests : UnitTestBase
{
    private readonly LogRecorder _log = new();

    [Fact]
    public async Task Given_A_Cancelled_Read_Its_Process_Is_Stopped()
    {
        // Arrange
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var documents = new DocumentProcess(DocumentRuntime.Current, _log);

        // Act
        var endless = documents.ReadAsync(HostileDocuments.DrawingsWithinDrawings(), DocumentKind.Pdf, 1, stop.Token);
        await stop.CancelAsync();
        var thrown = await Record.ExceptionAsync(() => endless);

        // Assert
        thrown.Should().BeAssignableTo<OperationCanceledException>();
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
        _log.Text.Should().Contain("pump pump");
        _log.Text.Should().NotContain("\n");
        _log.Text.Length.Should().BeLessThan(2_200);
    }

    [Fact]
    public async Task Given_No_Runtime_The_Document_Is_Not_Blamed()
    {
        // Act
        var error = await ErrorOfAsync(new DocumentRuntime("/nowhere/dotnet", "/nowhere/Flint.dll"));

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

    private async Task<FlintError> ErrorOfAsync(DocumentRuntime runtime)
    {
        var documents = new DocumentProcess(runtime, _log);
        var thrown = await Record.ExceptionAsync(() => documents.ReadAsync([1], DocumentKind.Pdf, 1, Ct));

        return ((FlintException)thrown!).Error;
    }
}
