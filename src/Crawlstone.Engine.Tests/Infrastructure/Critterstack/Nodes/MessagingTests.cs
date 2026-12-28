using Crawlstone.Engine.Tests.Testing.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Wolverine.Configuration;
using Wolverine.Runtime;

namespace Crawlstone.Engine.Tests.Infrastructure.Critterstack.Nodes;

[Collection(nameof(AppTestCollection))]
public class MessagingTests(AppFixture fixture) : TestBase(fixture)
{
    [Fact]
    public async Task Given_A_Sent_Message_Its_Handlers_Changes_Are_Saved()
    {
        // Arrange
        var command = new RecordNote(AggregateId, Data.Of<NoteTestData>().Text);

        // Act
        await SendMessageAndWaitAsync(command);

        // Assert
        var note = await LoadAsync<Note>(AggregateId);
        note.Should().Be(new Note(command.Id, command.Text));
    }

    [Fact]
    public async Task Given_A_Sent_Message_It_Travels_Through_A_Durable_Queue()
    {
        // Arrange
        var command = new RecordNote(AggregateId, Data.Of<NoteTestData>().Text);

        // Act
        var tracked = await SendMessageAndWaitAsync(command);

        // Assert
        var destination = tracked.Sent.SingleEnvelope<RecordNote>().Destination!;
        var runtime = Host.Services.GetRequiredService<IWolverineRuntime>();
        runtime.Endpoints.EndpointFor(destination)!.Mode.Should().Be(EndpointMode.Durable);
    }
}
