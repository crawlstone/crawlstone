using Crawlstone.Engine.Tests.Testing.Messaging;
namespace Crawlstone.Engine.Tests.Infrastructure.Critterstack.Persistence;

[Collection(nameof(AppTestCollection))]
public class EventClockTests(AppFixture fixture) : TestBase(fixture)
{
    // A type of its own: Marten stores nothing as a document any more that it has seen as an event
    private sealed record Noted(string Text);

    [Fact]
    public async Task Given_An_Event_Its_Time_Is_That_Of_The_Injected_Clock()
    {
        // Arrange
        var now = Fixture.Clock.GetUtcNow();

        // Act
        await Given(new Noted(Data.Of<NoteTestData>().Text));
        var stream = await FetchStreamAsync();

        // Assert
        stream.Should().ContainSingle();
        stream[0].Timestamp.Should().Be(now);
    }
}
