using Crawlstone.Engine.Features.Extraction;
using Crawlstone.Engine.Features.Extraction.Places;
using Crawlstone.Engine.Tests.Features.ApiKeys.Support;

namespace Crawlstone.Engine.Tests.Features.Extraction.Places;

public sealed class ModelRoomTests : UnitTestBase, IDisposable
{
    private readonly OptionsMonitorStub<LlmOptions> _options = new(With(places: 2));

    private readonly ModelRoom _room;

    public ModelRoomTests() => _room = new ModelRoom(_options);

    [Fact]
    public async Task Has_Room_For_Twice_The_Pages_Jobs_Can_Have_At_A_Model()
    {
        // Arrange
        var first = await _room.EnterAsync(Ct);
        using var second = await _room.EnterAsync(Ct);

        // Act
        var third = _room.EnterAsync(Ct);
        var isEarly = third.IsCompleted;
        first.Dispose();
        using var room = await third.WaitAsync(Ct);

        // Assert
        isEarly.Should().BeFalse();
        _room.Held.Should().Be(2);
    }

    [Fact]
    public async Task Given_Pages_That_Wait_Those_Of_Slow_Hosts_Still_Have_Room_Of_Their_Own()
    {
        // Arrange
        using var first = await _room.EnterAsync(Ct);
        using var second = await _room.EnterAsync(Ct);
        var waiting = _room.EnterAsync(Ct);

        // Act
        using var slow = _room.TryEnterFromSlowHost();

        // Assert
        slow.Should().NotBeNull();
        waiting.IsCompleted.Should().BeFalse();
    }

    [Fact]
    public async Task Given_No_Room_For_A_Slow_Host_The_Wait_For_It_Takes_None()
    {
        // Arrange
        using var first = _room.TryEnterFromSlowHost();
        using var second = _room.TryEnterFromSlowHost();
        var refused = _room.TryEnterFromSlowHost();

        // Act
        var waiting = _room.WaitForSlowHostAsync(Ct);
        var isEarly = waiting.IsCompleted;
        first!.Dispose();
        await waiting.WaitAsync(Ct);

        // Assert
        isEarly.Should().BeFalse();
        refused.Should().BeNull();
        _room.Held.Should().Be(1);
    }

    [Fact]
    public async Task Given_More_Places_In_The_Settings_There_Is_More_Room()
    {
        // Arrange
        using var first = await _room.EnterAsync(Ct);
        using var second = await _room.EnterAsync(Ct);
        var waiting = _room.EnterAsync(Ct);

        // Act
        _options.Change(With(places: 4));
        using var third = await waiting.WaitAsync(Ct);

        // Assert
        _room.Held.Should().Be(3);
    }

    private static LlmOptions With(int places) =>
        new()
        {
            ConcurrentPages = places
        };

    public void Dispose() => _room.Dispose();
}
