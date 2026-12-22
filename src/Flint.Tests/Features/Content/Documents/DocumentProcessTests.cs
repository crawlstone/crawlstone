using Flint.Features.Content;
using Flint.Features.Content.Documents;
using Flint.Tests.Features.Content.Documents.Support;
using Microsoft.Extensions.Logging.Abstractions;

namespace Flint.Tests.Features.Content.Documents;

public class DocumentProcessTests : UnitTestBase
{
    [Fact]
    public async Task Given_A_Cancelled_Read_Its_Process_Is_Stopped()
    {
        // Arrange
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var documents = new DocumentProcess(NullLogger.Instance);

        // Act
        var endless = documents.ReadAsync(HostileDocuments.DrawingsWithinDrawings(), DocumentKind.Pdf, 1, stop.Token);
        await stop.CancelAsync();
        var thrown = await Record.ExceptionAsync(() => endless);

        // Assert
        thrown.Should().BeAssignableTo<OperationCanceledException>();
    }
}
