using Crawlstone.Engine.Extraction.Options;
using Crawlstone.Engine.Extraction.Places;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.ApiKeys.Support;

namespace Crawlstone.Engine.Tests.Extraction.Places;

public sealed class ModelPlacesTests : UnitTestBase, IDisposable
{
    private readonly OptionsMonitorStub<LlmOptions> _options = new(With(places: 4));

    private readonly ModelPlaces _places;

    public ModelPlacesTests() => _places = new ModelPlaces(_options);

    [Fact]
    public async Task Pages_Of_Jobs_Get_Half_And_A_Caller_The_Next_One()
    {
        // Arrange
        using var first = await _places.EnterForJobAsync(owner: null, Ct);
        using var second = await _places.EnterForJobAsync(owner: null, Ct);

        // Act
        var third = _places.EnterForJobAsync(owner: null, Ct);
        using var caller = await _places.EnterAsync(owner: null, Ct).WaitAsync(Ct);
        var held = _places.Held;
        first.Dispose();
        using var next = await third.WaitAsync(Ct);

        // Assert
        held.Should().Be(3);
        _places.Held.Should().Be(3);
        _places.HeldByJobs.Should().Be(2);
    }

    [Fact]
    public async Task Given_A_Single_Place_Jobs_Get_It_Too()
    {
        // Act
        _options.Change(With(places: 1));
        using var place = await _places.EnterForJobAsync(owner: null, Ct).WaitAsync(Ct);

        // Assert
        _places.Held.Should().Be(1);
    }

    [Fact]
    public async Task Given_More_Places_In_The_Settings_Pages_Of_Jobs_And_Callers_That_Wait_Get_In()
    {
        // Arrange
        _options.Change(With(places: 1));
        using var held = await _places.EnterAsync(owner: null, Ct);
        var job = _places.EnterForJobAsync(owner: null, Ct);
        var caller = _places.EnterAsync(owner: null, Ct);

        // Act
        _options.Change(With(places: 3));
        using var first = await job.WaitAsync(Ct);
        using var second = await caller.WaitAsync(Ct);

        // Assert
        _places.Held.Should().Be(3);
    }

    [Fact]
    public async Task Given_A_Page_Of_A_Job_That_Is_Cancelled_While_It_Waits_Nothing_Stays_Held()
    {
        // Arrange
        _options.Change(With(places: 1));
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var held = await _places.EnterAsync(owner: null, Ct);
        var waiting = _places.EnterForJobAsync(owner: null, leaving.Token);

        // Act
        await leaving.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting);
        held.Dispose();

        // Assert
        _places.Held.Should().Be(0);
        _places.HeldByJobs.Should().Be(0);
    }

    [Fact]
    public async Task Given_Twice_As_Many_Callers_Waiting_As_There_Are_Places_The_Next_Is_Refused()
    {
        // Arrange
        _options.Change(With(places: 1));
        var held = await _places.EnterAsync(owner: null, Ct);
        var first = _places.EnterAsync(owner: null, Ct);
        _places.EnsureRoom(owner: null);
        var second = _places.EnterAsync(owner: null, Ct);

        // Act
        var refused = Record.Exception(() => _places.EnsureRoom(owner: null));
        held.Dispose();
        (await first).Dispose();
        (await second).Dispose();

        // Assert
        refused.Assert.Refused(ErrorCode.RateLimited);
        _places.CallersWaiting.Should().Be(0);
    }

    [Fact]
    public async Task Given_An_Owner_Whose_Model_Is_Slow_Another_One_Gets_A_Place_At_Once()
    {
        // Arrange
        _options.Change(With(places: 8));
        using var held = await _places.EnterAsync("slow", Ct);
        using var heldByJob = await _places.EnterForJobAsync("slow", Ct);
        var next = _places.EnterAsync("slow", Ct);
        var nextOfJob = _places.EnterForJobAsync("slow", Ct);

        // Act
        using var other = await _places.EnterAsync("quick", Ct).WaitAsync(Ct);
        using var otherOfJob = await _places.EnterForJobAsync("quick", Ct).WaitAsync(Ct);

        // Assert
        next.IsCompleted.Should().BeFalse();
        nextOfJob.IsCompleted.Should().BeFalse();
        _places.Held.Should().Be(4);
        _places.CallersWaiting.Should().Be(0);

        held.Dispose();
        heldByJob.Dispose();
        (await next.WaitAsync(Ct)).Dispose();
        (await nextOfJob.WaitAsync(Ct)).Dispose();
    }

    [Fact]
    public async Task Given_An_Owner_With_A_Full_Line_Only_The_Next_Of_That_Owner_Is_Refused()
    {
        // Arrange
        _options.Change(With(places: 8));
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        using var held = await _places.EnterAsync("slow", Ct);
        var waiting = Enumerable.Range(0, 2).Select(_ => _places.EnterAsync("slow", leaving.Token)).ToList();

        // Act
        var refused = _places.FindRefusal("slow");
        var other = _places.FindRefusal("quick");
        var ofServer = _places.FindRefusal(owner: null);
        await leaving.CancelAsync();
        await Record.ExceptionAsync(() => Task.WhenAll(waiting));

        // Assert
        refused.Assert.Refused(ErrorCode.RateLimited);
        other.Should().BeNull();
        ofServer.Should().BeNull();
        _places.FindRefusal("slow").Should().BeNull();
    }

    [Fact]
    public async Task Given_More_Places_In_The_Settings_An_Owner_Gets_More_Too()
    {
        // Arrange
        _options.Change(With(places: 8));
        using var held = await _places.EnterAsync("one", Ct);
        var waiting = _places.EnterAsync("one", Ct);

        // Act
        _options.Change(With(places: 16));
        using var second = await waiting.WaitAsync(Ct);

        // Assert
        _places.Held.Should().Be(2);
    }

    [Fact]
    public async Task Given_A_Page_With_An_Owner_That_Is_Cancelled_In_The_Line_Its_Part_Is_Free_Again()
    {
        // Arrange
        _options.Change(With(places: 1));
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var held = await _places.EnterAsync(owner: null, Ct);
        var waiting = _places.EnterAsync("one", leaving.Token);

        // Act
        await leaving.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting);
        held.Dispose();
        using var next = await _places.EnterAsync("one", Ct).WaitAsync(Ct);

        // Assert
        _places.Held.Should().Be(1);
    }

    private static LlmOptions With(int places) =>
        new()
        {
            ConcurrentPages = places
        };

    public void Dispose() => _places.Dispose();
}
