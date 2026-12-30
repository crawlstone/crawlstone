using Crawlstone.Engine.Extraction.Options;
using Crawlstone.Engine.Extraction.Places;
using Crawlstone.Engine.Tests.ApiKeys.Support;

namespace Crawlstone.Engine.Tests.Extraction.Places;

public sealed class ModelRoomTests : UnitTestBase, IDisposable
{
    private readonly OptionsMonitorStub<LlmOptions> _options = new(With(places: 2));

    private readonly ModelRoom _room;

    public ModelRoomTests() => _room = new ModelRoom(_options);

    [Fact]
    public async Task Has_Room_For_Twice_The_Pages_Jobs_Can_Have_At_A_Model()
    {
        // Arrange
        var first = await _room.EnterAsync(owner: null, Ct);
        using var second = await _room.EnterAsync(owner: null, Ct);

        // Act
        var third = _room.EnterAsync(owner: null, Ct);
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
        using var first = await _room.EnterAsync(owner: null, Ct);
        using var second = await _room.EnterAsync(owner: null, Ct);
        var waiting = _room.EnterAsync(owner: null, Ct);

        // Act
        using var slow = _room.TryEnterFromSlowHost(owner: null);

        // Assert
        slow.Should().NotBeNull();
        waiting.IsCompleted.Should().BeFalse();
    }

    [Fact]
    public async Task Given_No_Room_For_A_Slow_Host_The_Wait_For_It_Takes_None()
    {
        // Arrange
        using var first = _room.TryEnterFromSlowHost(owner: null);
        using var second = _room.TryEnterFromSlowHost(owner: null);
        var refused = _room.TryEnterFromSlowHost(owner: null);

        // Act
        var waiting = _room.WaitForSlowHostAsync(owner: null, Ct);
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
        using var first = await _room.EnterAsync(owner: null, Ct);
        using var second = await _room.EnterAsync(owner: null, Ct);
        var waiting = _room.EnterAsync(owner: null, Ct);

        // Act
        _options.Change(With(places: 4));
        using var third = await waiting.WaitAsync(Ct);

        // Assert
        _room.Held.Should().Be(3);
    }

    [Fact]
    public async Task Given_An_Owner_Whose_Pages_Wait_Those_Of_Another_Have_Room()
    {
        // Arrange
        _options.Change(With(places: 8));
        using var first = await _room.EnterAsync("slow", Ct);
        using var second = await _room.EnterAsync("slow", Ct);
        var waiting = _room.EnterAsync("slow", Ct);

        // Act
        using var other = await _room.EnterAsync("quick", Ct).WaitAsync(Ct);

        // Assert
        waiting.IsCompleted.Should().BeFalse();
        _room.Held.Should().Be(3);
    }

    [Fact]
    public async Task Given_An_Owner_Without_Room_For_A_Slow_Host_Another_Has_It_And_The_Wait_Takes_None()
    {
        // Arrange
        _options.Change(With(places: 8));
        using var first = _room.TryEnterFromSlowHost("slow");
        using var second = _room.TryEnterFromSlowHost("slow");
        var refused = _room.TryEnterFromSlowHost("slow");
        var waiting = _room.WaitForSlowHostAsync("slow", Ct);

        // Act
        using var other = _room.TryEnterFromSlowHost("quick");
        var isEarly = waiting.IsCompleted;
        first!.Dispose();
        await waiting.WaitAsync(Ct);

        // Assert
        refused.Should().BeNull();
        other.Should().NotBeNull();
        isEarly.Should().BeFalse();
        _room.Held.Should().Be(2);
    }

    [Fact]
    public void Given_No_Room_For_Any_Slow_Host_An_Owner_Without_It_Keeps_No_Part()
    {
        // Arrange
        using var first = _room.TryEnterFromSlowHost(owner: null);
        var second = _room.TryEnterFromSlowHost(owner: null);
        var refused = Enumerable.Range(0, 3).Select(_ => _room.TryEnterFromSlowHost("one")).ToList();

        // Act
        second!.Dispose();
        using var next = _room.TryEnterFromSlowHost("one");

        // Assert
        refused.Should().AllSatisfy(place => place.Should().BeNull());
        next.Should().NotBeNull();
    }

    private static LlmOptions With(int places) =>
        new()
        {
            ConcurrentPages = places
        };

    public void Dispose() => _room.Dispose();
}
