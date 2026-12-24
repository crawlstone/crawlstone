using Crawlstone.Engine.Features.Extraction;
using Crawlstone.Engine.Features.Extraction.Places;
using Crawlstone.Engine.Infrastructure.Errors;
using Crawlstone.Engine.Tests.Features.ApiKeys.Support;

namespace Crawlstone.Engine.Tests.Features.Extraction.Places;

public sealed class ModelPlacesTests : UnitTestBase, IDisposable
{
    private readonly OptionsMonitorStub<LlmOptions> _options = new(With(places: 4));

    private readonly ModelPlaces _places;

    public ModelPlacesTests() => _places = new ModelPlaces(_options);

    [Fact]
    public async Task Pages_Of_Jobs_Get_Half_And_A_Caller_The_Next_One()
    {
        // Arrange
        using var first = await _places.EnterForJobAsync(Ct);
        using var second = await _places.EnterForJobAsync(Ct);

        // Act
        var third = _places.EnterForJobAsync(Ct);
        using var caller = await _places.EnterAsync(Ct).WaitAsync(Ct);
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
        using var place = await _places.EnterForJobAsync(Ct).WaitAsync(Ct);

        // Assert
        _places.Held.Should().Be(1);
    }

    [Fact]
    public async Task Given_More_Places_In_The_Settings_Pages_Of_Jobs_And_Callers_That_Wait_Get_In()
    {
        // Arrange
        _options.Change(With(places: 1));
        using var held = await _places.EnterAsync(Ct);
        var job = _places.EnterForJobAsync(Ct);
        var caller = _places.EnterAsync(Ct);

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
        var held = await _places.EnterAsync(Ct);
        var waiting = _places.EnterForJobAsync(leaving.Token);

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
        var held = await _places.EnterAsync(Ct);
        var first = _places.EnterAsync(Ct);
        _places.EnsureRoom();
        var second = _places.EnterAsync(Ct);

        // Act
        var refused = Record.Exception(_places.EnsureRoom);
        held.Dispose();
        (await first).Dispose();
        (await second).Dispose();

        // Assert
        refused.Assert.Refused(ErrorCode.RateLimited);
        _places.CallersWaiting.Should().Be(0);
    }

    private static LlmOptions With(int places) =>
        new()
        {
            ConcurrentPages = places
        };

    public void Dispose() => _places.Dispose();
}
